# 물과 빵, 모자란 재료 알림의 시안을 만든다. (저장소 맨 위에서 Git Bash로: perl Docs/UI/만들기/물과빵_build.pl)
# 물과빵_배경.jpg: 야채가 5장씩 남은 가게에서 Play로 찍은 화면. 구름 말풍선이 뜬 넷이 모두 물과 빵 손님이다 (2026-12-30)
use strict; use MIME::Base64;
sub raw { open(my $f,'<:raw',$_[0]) or die "$_[0]: $!"; local $/; my $d=<$f>; die "LFS 포인터라 먼저 git lfs pull: $_[0]" if $d=~/^version https:\/\/git-lfs/; $d }
sub b { encode_base64(raw($_[0]),'') }
my $D='Docs/UI/만들기/'; my $U='Assets/_Project/Art/UI/'; my $T=raw($D.'물과빵_tpl.html');
my %V=(FONT=>b('Assets/_Project/Art/Fonts/Jua-Regular.ttf'),BG=>b($D.'물과빵_배경.jpg'),CLOUD=>b($U.'Paper/UI_CloudBubble.png'),
  LETTUCE=>b($U.'Icons/Ingredients/Icon_Lettuce.png'),TOMATO=>b($U.'Icons/Ingredients/Icon_Tomato.png'),ONION=>b($U.'Icons/Ingredients/Icon_Onion.png'));
$T=~s/%%([A-Z]+)%%/exists $V{$1}?$V{$1}:die "없는 자리: $1"/ge;
open(my $o,'>:raw','Docs/UI/물과빵_시안.html') or die; print $o $T; close $o; printf "%d KB\n",length($T)/1024;
