# 가게 첫날 안내의 시안을 만든다. (저장소 맨 위에서 Git Bash로: perl Docs/UI/만들기/첫날안내_build.pl)
# 첫날안내_가게.jpg: Docs/Art/시안/잠자리/가게_C.png에서 사람을 지운 것. 첫날안내_마을.jpg: Docs/Art/시안/마을/나무덤불_유니티_마을.jpg
# 첫날안내_마녀.png, 첫날안내_손님.png: Docs/Art/시안/손님/의 작은마녀/옷_동작.png, 기본손님/유니티.png, 동물손님/유니티.png에서 오려 낸 것
use strict; use MIME::Base64;
sub raw { open(my $f,'<:raw',$_[0]) or die "$_[0]: $!"; local $/; my $d=<$f>; die "LFS 포인터라 먼저 git lfs pull: $_[0]" if $d=~/^version https:\/\/git-lfs/; $d }
sub b { encode_base64(raw($_[0]),'') }
my $D='Docs/UI/만들기/'; my $U='Assets/_Project/Art/UI/'; my $T=raw($D.'첫날안내_tpl.html');
my %V=(FONT=>b('Assets/_Project/Art/Fonts/Jua-Regular.ttf'),SHOP=>b($D.'첫날안내_가게.jpg'),VILLAGE=>b($D.'첫날안내_마을.jpg'),
  WITCH=>b($D.'첫날안내_마녀.png'),GUESTS=>b($D.'첫날안내_손님.png'),TORN=>b($U.'Paper/UI_PaperTorn.png'),TAG=>b($U.'Paper/UI_PaperTag.png'),
  WIDE=>b($U.'Paper/UI_PaperWide.png'),KEY=>b($U.'Paper/UI_Key.png'),CLOUD=>b($U.'Paper/UI_CloudBubble.png'),SANDWICH=>b($U.'Icons/Icon_Sandwich_Temp.png'),
  SILVER=>b($U.'Coins/UI_CoinSilver.png'),BRONZE=>b($U.'Coins/UI_CoinBronze.png'));
my @I=qw(Ham Turkey Tuna American Cheddar EggMayo Bacon Pepperoni Salami Chicken Mozzarella RoastBeef Lettuce Tomato Onion Cucumber Pickle Mayo GreenPepper HoneyMustard SweetChilli Olive Jalapeno Avocado);
$V{ICONS}='{'.join(',',map{"$_:'".b($U."Icons/Ingredients/Icon_$_.png")."'"}@I).'}';
$T=~s/%%([A-Z]+)%%/exists $V{$1}?$V{$1}:die "없는 자리: $1"/ge;
open(my $o,'>:raw','Docs/UI/첫날안내_시안.html') or die; print $o $T; close $o; printf "%d KB\n",length($T)/1024;
