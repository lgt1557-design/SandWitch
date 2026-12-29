# 아침 재료 준비의 시안을 만든다. (저장소 맨 위에서 Git Bash로: perl Docs/UI/만들기/아침준비_build.pl)
use strict; use MIME::Base64;
sub raw { open(my $f,'<:raw',$_[0]) or die "$_[0]: $!"; local $/; <$f> }
sub b { encode_base64(raw($_[0]),'') }
my $D='Docs/UI/만들기/'; my $A='Assets/_Project/Art/'; my $T=raw($D.'아침준비_tpl.html');
my @I=qw(Ham Turkey Tuna Chicken American Cheddar EggMayo Mozzarella Bacon Pepperoni Salami RoastBeef Lettuce Tomato Onion Olive Cucumber Pickle Mayo Jalapeno GreenPepper HoneyMustard SweetChilli Avocado);
my %V=(FONT=>b($A.'Fonts/Jua-Regular.ttf'),BG=>b($D.'정산_배경.jpg'),SHOP=>b($D.'쿼터뷰가게_배경1.jpg'),PAPER=>b($A.'UI/Paper/UI_PaperWide.png'),
 ICONS=>join('',map{".i-$_\{background-image:url(data:image/png;base64,".b($A."UI/Icons/Ingredients/Icon_$_.png").")}\n"}@I));
$T=~s/%%([A-Z]+)%%/exists $V{$1}?$V{$1}:die "없는 자리: $1"/ge;
open(my $o,'>:raw','Docs/UI/아침준비_시안.html') or die; print $o $T; close $o; printf "%d KB\n",length($T)/1024;
