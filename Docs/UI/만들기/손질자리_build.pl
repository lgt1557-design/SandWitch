# 고기와 야채 손질 자리 시안을 만든다. (저장소 맨 위에서 Git Bash로: perl Docs/UI/만들기/손질자리_build.pl)
# 배경은 첫날안내_가게.jpg. 거기에 빠진 창고의 조리 탁자만 물과빵_배경.jpg에서 오려 얹는다.
use strict; use MIME::Base64;
sub raw { open(my $f,'<:raw',$_[0]) or die "$_[0]: $!"; local $/; my $d=<$f>; die "LFS 포인터라 먼저 git lfs pull: $_[0]" if $d=~/^version https:\/\/git-lfs/; $d }
sub b { encode_base64(raw($_[0]),'') }
my $D='Docs/UI/만들기/'; my $U='Assets/_Project/Art/UI/'; my $T=raw($D.'손질자리_tpl.html');
my %V=(FONT=>b('Assets/_Project/Art/Fonts/Jua-Regular.ttf'),SHOP=>b($D.'첫날안내_가게.jpg'),REAL=>b($D.'물과빵_배경.jpg'),WITCH=>b($D.'첫날안내_마녀.png'),
  TORN=>b($U.'Paper/UI_PaperTorn.png'),TAG=>b($U.'Paper/UI_PaperTag.png'),BRONZE=>b($U.'Coins/UI_CoinBronze.png'));
my @I=qw(Ham Turkey Tuna American Cheddar EggMayo Bacon Pepperoni Salami Chicken Mozzarella RoastBeef Lettuce Tomato Onion Cucumber Pickle Mayo GreenPepper HoneyMustard SweetChilli Olive Jalapeno Avocado);
$V{ICONS}=join('',map{".i-$_\{background-image:url(data:image/png;base64,".b($U."Icons/Ingredients/Icon_$_.png").")}"}@I);
$T=~s/%%([A-Z]+)%%/exists $V{$1}?$V{$1}:die "없는 자리: $1"/ge;
open(my $o,'>:raw','Docs/UI/손질자리_시안.html') or die; print $o $T; close $o; printf "%d KB\n",length($T)/1024;
