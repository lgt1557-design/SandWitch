# 라운드마다 다른 주문의 시안을 만든다. (저장소 맨 위에서 Git Bash로: perl Docs/UI/만들기/라운드주문_build.pl)
use strict; use MIME::Base64;
sub raw { open(my $f,'<:raw',$_[0]) or die "$_[0]: $!"; local $/; <$f> }
sub b { encode_base64(raw($_[0]),'') }
my $A='Assets/_Project/'; my $U=$A.'Art/UI/'; my $D='Docs/UI/만들기/'; my $H='Docs/Art/시안/토끼거북이/';
my %S=(key=>'Skins/Wood/Wood_Key',enter=>'Skins/Wood/Wood_Confirm',wrong=>'Feel/Feel_Wrong',undo=>'Feel/Feel_Undo',lost=>'Feel/Feel_ComboBreak',shield=>'Feel/Feel_Shield');
my $T=raw($D.'라운드주문_tpl.html'); my %I=map{$_=>1}($T=~/[가-힣\x80-\xff]+:([A-Z][A-Za-z]+)/g);
my %V=(FONT=>b($A.'Art/Fonts/Jua-Regular.ttf'),PAPER=>b($U.'Paper/UI_PaperTorn.png'),SHIELD=>b($U.'Paper/UI_Shield.png'),BMASK=>b($U.'Paper/UI_BottleMask.png'),BBACK=>b($U.'Paper/UI_BottleBack.png'),BFRONT=>b($U.'Paper/UI_BottleFront.png'),
 BG1=>b($D.'조리대주문서_배경.png'),BG2=>b($D.'치는재미_배경.jpg'),HARE=>b($H.'토끼_3D용.png'),TURTLE=>b($H.'거북이_3D용.png'),FHARE=>b($U.'HerbCard/Herb_Hare_Awake.png'),FTURTLE=>b($U.'HerbCard/Herb_Turtle_Awake.png'),FWITCH=>b($U.'HerbCard/Herb_Witch_Awake.png'),
 SOUNDS=>'{'.join(',',map{"\"$_\":\"".b($A."Audio/$S{$_}.wav").'"'}sort keys %S).'}',
 ICONS=>'{'.join(',',map{my $p=$U."Icons/Ingredients/Icon_$_.png"; $p="Docs/Art/모델/바다재료/Icon_$_.png" unless -e $p; "\"$_\":\"".b($p).'"'}sort keys %I).'}');
$T=~s/%%([A-Z0-9]+)%%/exists $V{$1}?$V{$1}:die "없는 자리: $1"/ge;
open(my $o,'>:raw','Docs/UI/라운드주문_시안.html') or die; print $o $T; close $o; printf "아이콘 %d개, %d KB\n",scalar(keys %I),length($T)/1024;
