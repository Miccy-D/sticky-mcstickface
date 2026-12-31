# Sticky McStickface array helper. The app sends this to Linux (WSL) on standard input and then sends one command per line.
# It joins one ordinary file per stick into a Linux RAID array. It never formats a stick or touches any other file on it.
# When its input closes, for any reason, it stops every array it started.
#
# Commands:  <number> check | create | start | drop | join | status | verify | stop
# Replies:   "= <number> ok ..." or "= <number> err <code> <text>".  Lines starting "# " are for the activity log.
sticky_main() {
set -u; shopt -s nullglob; export LC_ALL=C PATH=/usr/sbin:/usr/bin:/sbin:/bin
exec 3<&0 0</dev/null
WORK=/run/sticky-mcstickface; SHOW=/mnt/wsl; DIR=StickyArray
declare -A MD LEVEL N PLACE LOOP     # LOOP is keyed by "array/piece"

log()   { printf '# %s\n' "${*//$'\n'/ | }"; }
run()   { local o rc; o=$("$@" 2>&1 3<&-); rc=$?; [ $rc -ne 0 ] && log "$1 ${2-} ended with $rc: $o"; return $rc; }
quiet() { "$@" >/dev/null 2>&1 3<&-; }
need()  { case $1 in linear|0) echo "$2";; 1) echo 1;; 5) echo $(($2-1));; 6) echo $(($2-2));; esac; }
safe()  { case $1 in 1|5|6) return 0;; esac; return 1; }
sys()   { echo "/sys/block/$(basename "${MD[$1]}")/md"; }
uuid_of() { mdadm --examine --export "$1" 2>/dev/null 3<&- | sed -n 's/^MD_UUID=//p' | tr -d ':'; }
stick_dir() { echo "$WORK/${1:0:8}-$2"; }
free_md() { local i; for i in $(seq 100 163); do [ -e "/sys/block/md$i" ] || { echo "/dev/md$i"; return; }; done; }

attach() { # array piece letter
  local d f l; d=$(stick_dir "$1" "$2"); f="$d/$DIR/array-$1-$2.img"
  detach "$1" "$2"; mkdir -p "$d"
  run mount -t drvfs "$3:" "$d" || return 1
  [ -f "$f" ] || { log "piece $2 is not on $3:"; quiet umount "$d"; return 1; }
  l=$(losetup --find --show "$f" 2>&1 3<&-) || { log "losetup: $l"; quiet umount "$d"; return 1; }
  LOOP[$1/$2]=$l
}
detach() { # array piece
  local d l; d=$(stick_dir "$1" "$2"); l=${LOOP[$1/$2]:-}
  if [ -n "$l" ]; then quiet losetup -d "$l"; unset "LOOP[$1/$2]"; fi
  # A stick that was pulled out leaves a dead mount that can't even be looked at, so ask the mount table instead.
  local i; for i in 1 2 3; do grep -qF " $d " /proc/mounts || break; quiet umount "$d" || quiet umount -l "$d"; done
  [ -d "$d" ] && quiet rmdir "$d"; return 0
}
detach_all() { local k; for k in "${!LOOP[@]}"; do [ "${k%/*}" = "$1" ] && detach "$1" "${k#*/}"; done; return 0; }

# Linux can notice the pieces and start an array by itself, which would keep them busy.
clear_stray() { # array
  local k m h tries
  for tries in 1 2 3; do
    quiet udevadm settle --timeout=3
    for k in "${!LOOP[@]}"; do [ "${k%/*}" = "$1" ] || continue
      for h in /sys/block/"$(basename "${LOOP[$k]}")"/holders/md*; do m=/dev/$(basename "$h"); [ "$m" = "${MD[$1]:-}" ] || { quiet umount "$m"; quiet mdadm --stop "$m"; }; done
    done
  done
}
lingering() { # array: is an earlier run of it still being held open by a program?
  local h m i
  for h in /sys/block/md*/md; do m=/dev/$(basename "${h%/md}"); [ "$(mdadm --detail --export "$m" 2>/dev/null 3<&- | sed -n 's/^MD_UUID=//p' | tr -d ':')" = "$1" ] || continue
    for i in 1 2 3; do quiet mdadm --stop "$m" && continue 2; sleep 0.5; done; return 0
  done; return 1
}
present() { # array -> number of working pieces
  local s c=0; for s in "$(sys "$1")"/dev-*/state; do case $(cat "$s" 2>/dev/null) in *in_sync*) c=$((c+1));; esac; done; echo $c
}
show() { # array: open it as a folder
  local p=${PLACE[$1]}; mkdir -p "$p"; run mount -o noatime,errors=remount-ro "${MD[$1]}" "$p" || return 1; chmod 0777 "$p"
}
close_array() { # array [force]
  local p=${PLACE[$1]:-} m=${MD[$1]:-} i
  if [ -n "$p" ] && mountpoint -q "$p"; then
    [ "${2-}" = force ] || quiet sync -f "$p"
    for i in 1 2 3 4 5; do quiet umount "$p" && break; sleep 0.5; done
    if mountpoint -q "$p"; then [ "${2-}" = force ] || return 1; quiet sync -f "$p"; quiet umount -l "$p"; fi
  fi
  if [ -n "$m" ] && [ -e "/sys/block/$(basename "$m")/md" ]; then
    for i in 1 2 3 4 5 6; do quiet mdadm --stop "$m" && break; sleep 0.5; done
    # A program can still hold a file after a forced stop. Everything is saved, but the sticks are in use until it lets go.
    [ "${2-}" = force ] && [ "$(cat "/sys/block/$(basename "$m")/md/array_state" 2>/dev/null || echo clear)" != clear ] && [ "${3-}" != lost ] && return 2
  fi
  detach_all "$1"; [ -n "$p" ] && [ -d "$p" ] && quiet rmdir "$p"
  unset "MD[$1]" "LEVEL[$1]" "N[$1]" "PLACE[$1]"; return 0
}
attach_list() { # array list(piece:letter,...)
  local x; for x in ${2//,/ }; do attach "$1" "${x%:*}" "${x#*:}" || return 1; done; clear_stray "$1"
}
rejoin() { # array piece: start this piece from scratch, because it missed what changed while it was out
  local l=${LOOP[$1/$2]} m=${MD[$1]} i
  quiet mdadm "$m" --fail detached; quiet mdadm "$m" --remove detached; quiet mdadm "$m" --remove failed
  quiet mdadm --zero-superblock "$l"
  for i in 1 2 3 no; do [ $i = no ] && return 1; run mdadm "$m" --add "$l" && break; sleep 1; done
  # One more copy for a mirror: tell Linux there is now room for it, or it would only stand by.
  [ "${LEVEL[$1]}" = 1 ] && [ "$(cat "$(sys "$1")/raid_disks")" -lt "${N[$1]}" ] || return 0
  for i in 1 2 3 4 5; do run mdadm --grow "$m" --raid-devices="${N[$1]}" && return 0; sleep 2; done
  quiet mdadm "$m" --remove "$l"; return 1
}
valid() { [[ $1 =~ ^[0-9a-f]{32}$ ]]; }

do_check() {
  local v l=""; command -v mdadm >/dev/null || { [ -e /usr/bin/apt-get ] && ERR="nomdadm mdadm is not installed" || ERR="nomdadm-noapt mdadm is not installed"; return 1; }
  command -v mkfs.ext4 >/dev/null || { ERR="nomkfs mkfs.ext4 is missing"; return 1; }
  quiet modprobe linear && l=$l,linear; quiet modprobe raid0 && l=$l,0; quiet modprobe raid1 && l=$l,1; quiet modprobe raid456 && l=$l,5,6
  [ -e /proc/mdstat ] && [ -n "$l" ] || { ERR="noraid this Linux kernel has no RAID support"; return 1; }
  v=$(mdadm --version 2>&1 | grep -oE 'v[0-9.]+' | head -1); OUT="kernel=$(uname -r) mdadm=${v#v} levels=${l#,}"
}
do_create() { # array level n name pieces
  local a=$1 lv=$2 n=$3 m i o=(); valid "$a" || return 1
  [ -z "${MD[$a]:-}" ] || { ERR="running it is already running"; return 1; }
  attach_list "$a" "$5" || { ERR="attach Linux could not open a piece"; detach_all "$a"; return 1; }
  m=$(free_md); MD[$a]=$m; LEVEL[$a]=$lv; N[$a]=$n; PLACE[$a]=$SHOW/$4
  # The files are all zeros, which is already a consistent mirror or parity set, so no first sync is needed.
  safe "$lv" && o+=(--assume-clean --bitmap=internal); case $lv in 0|5|6) o+=(--chunk=64);; esac
  local d=(); for ((i=1;i<=n;i++)); do d+=("${LOOP[$a/$i]}"); done
  run mdadm --create "$m" --run --level="$lv" --raid-devices="$n" --metadata=1.2 --homehost=any --name=sticky --uuid="${a:0:8}:${a:8:8}:${a:16:8}:${a:24:8}" "${o[@]}" "${d[@]}" \
    && run mkfs.ext4 -q -F -m 0 -E nodiscard,lazy_itable_init=0,lazy_journal_init=0 "$m" && show "$a" \
    || { ERR="create Linux could not build the array"; close_array "$a" force; return 1; }
  OUT="${PLACE[$a]}"
}
do_start() { # array level n name pieces [force]
  local x a=$1 lv=$2 n=$3 m k have=0 good=() f=(); valid "$a" || return 1
  [ -z "${MD[$a]:-}" ] || { ERR="running it is already running"; return 1; }
  if lingering "$a"; then ERR="lingering"; return 1; fi
  for x in ${5//,/ }; do attach "$a" "${x%:*}" "${x#*:}"; done; clear_stray "$a" # it may be able to start without one
  m=$(free_md); MD[$a]=$m; LEVEL[$a]=$lv; N[$a]=$n; PLACE[$a]=$SHOW/$4
  for k in "${!LOOP[@]}"; do [ "${k%/*}" = "$a" ] || continue; [ "$(uuid_of "${LOOP[$k]}")" = "$a" ] && { good+=("${LOOP[$k]}"); have=$((have+1)); }; done
  [ $have -ge "$(need "$lv" "$n")" ] || { ERR="few only $have usable pieces"; close_array "$a" force; return 1; }
  [ "${6-}" = force ] && f=(--force)
  if ! run mdadm --assemble "$m" --run "${f[@]}" "${good[@]}" || [ "$(present "$a")" -lt "$(need "$lv" "$n")" ]; then
    ERR="stale the pieces do not agree with each other"; close_array "$a" force; return 1; fi
  [ "${6-}" = force ] && run fsck.ext4 -y "$m"
  show "$a" || { ERR="mount the array started but its files could not be opened"; close_array "$a" force; return 1; }
  if safe "$lv"; then for k in "${!LOOP[@]}"; do [ "${k%/*}" = "$a" ] || continue; [ -e "/sys/block/$(basename "$m")/slaves/$(basename "${LOOP[$k]}")" ] || rejoin "$a" "${k#*/}"; done; fi
  OUT="${PLACE[$a]}"
}
do_drop() { # array piece
  local a=$1 l=${LOOP[$1/$2]:-} i; [ -n "${MD[$a]:-}" ] || { ERR="notrunning"; return 1; }
  [ -n "$l" ] || { OUT=running; return 0; }
  if safe "${LEVEL[$a]}"; then
    quiet mdadm "${MD[$a]}" --fail "$l"; for i in 1 2 3 4; do quiet mdadm "${MD[$a]}" --remove "$l" && break; sleep 0.5; done
    if [ "$(present "$a")" -ge "$(need "${LEVEL[$a]}" "${N[$a]}")" ]; then detach "$a" "$2"; OUT=running; return 0; fi
  fi
  close_array "$a" force lost; OUT=lost
}
do_join() { # array piece letter [n]
  local was=${N[$1]:-}
  [ -n "${MD[$1]:-}" ] || { ERR="notrunning"; return 1; }
  safe "${LEVEL[$1]}" || { ERR="unsafe"; return 1; }
  attach "$1" "$2" "$3" || { ERR="attach the piece could not be opened"; return 1; }; clear_stray "$1"
  [ "${LEVEL[$1]}" = 1 ] && [ "${4:-0}" -gt "$was" ] && N[$1]=$4
  [ -e "/sys/block/$(basename "${MD[$1]}")/slaves/$(basename "${LOOP[$1/$2]}")" ] || rejoin "$1" "$2" || { ERR="join the piece could not rejoin"; N[$1]=$was; detach "$1" "$2"; return 1; }
}
do_status() { # array -> action percent mismatches usedKB totalKB piece=state...
  local a=$1 s i st act pc=0 x u; [ -n "${MD[$a]:-}" ] || { ERR="notrunning"; return 1; }
  s=$(sys "$a"); act=$(cat "$s/sync_action" 2>/dev/null || echo idle); x=$(cat "$s/sync_completed" 2>/dev/null || echo none)
  [[ $x =~ ^([0-9]+)\ /\ ([0-9]+)$ ]] && pc=$((100*BASH_REMATCH[1]/BASH_REMATCH[2]))
  u=$(df -Pk "${PLACE[$a]}" 2>/dev/null | awk 'NR==2{print $3,$2}'); OUT="$act $pc $(cat "$s/mismatch_cnt" 2>/dev/null || echo 0) ${u:-0 0}"
  for ((i=1;i<=N[$a];i++)); do st=out; x=${LOOP[$a/$i]:-}
    if [ -n "$x" ]; then case $(cat "$s/dev-$(basename "$x")/state" 2>/dev/null) in *faulty*) st=failed;; *in_sync*) st=ok;; *spare*|*write*) st=rebuilding;; esac; fi; OUT="$OUT $i=$st"; done
}
do_verify() { [ -n "${MD[$1]:-}" ] && safe "${LEVEL[$1]}" && echo check > "$(sys "$1")/sync_action"; }
do_stop() { [ -n "${MD[$1]:-}" ] || return 0; close_array "$1" "${2-}"; case $? in 0) return 0;; 2) ERR="held";; *) ERR="busy";; esac; return 1; }

finish() { trap '' HUP TERM INT PIPE; local a; for a in "${!MD[@]}"; do close_array "$a" force; done; quiet rmdir "$WORK"; exit 0; }
trap finish HUP TERM INT PIPE
mkdir -p "$WORK" "$SHOW"; echo "= 0 ok ready"
while IFS=' ' read -r -u 3 id verb rest; do
  [ -n "$id" ] || continue; verb=${verb%$'\r'}; rest=${rest%$'\r'}; OUT=""; ERR="failed"
  case $verb in
    check|create|start|drop|join|status|verify|stop) if do_$verb $rest; then echo "= $id ok $OUT"; else echo "= $id err $ERR"; fi;;
    *) echo "= $id err unknown";;
  esac
done
finish
}
sticky_main
