# 손님이 말풍선으로 주문하는 화면의 시안을 만든다. (저장소 맨 위에서 Git Bash로: perl Docs/UI/만들기/손님주문_build.pl)
use strict; use MIME::Base64;
sub raw { open(my $f,'<:raw',$_[0]) or die "$_[0]: $!"; local $/; <$f> }
sub b { encode_base64(raw($_[0]),'') }
my $U='Assets/_Project/Art/UI/'; my $D='Docs/UI/만들기/';
my $T=raw($D.'손님주문_tpl.html');
my %V=(FONT=>b('Assets/_Project/Art/Fonts/Jua-Regular.ttf'),BG=>b($D.'손님주문_배경.png'),FLY=>b($U.'Bugs/UI_Butterfly_Sheet.png'),
 ICONS=>'{'.join(',',map{"\"$_\":\"".b($U."Icons/Ingredients/Icon_$_.png").'"'}qw(Ham Turkey Tuna Chicken American Cheddar EggMayo Mozzarella Bacon Pepperoni Salami RoastBeef)).'}');
$T=~s/%%([A-Z]+)%%/exists $V{$1}?$V{$1}:die "없는 자리: $1"/ge;
open(my $o,'>:raw','Docs/UI/손님주문_시안.html') or die; print $o $T; close $o; printf "%d KB\n",length($T)/1024;
