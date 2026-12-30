# 뒤로 넓힌 가게 시안을 만든다. (저장소 맨 위에서 Git Bash로: perl Docs/UI/만들기/뒤쪽구역_build.pl)
# 게임의 FBX와 그림을 그대로 읽어 페이지 안에 넣고, 페이지가 게임 카메라의 값으로 그린다. 게임을 고치지 않는다.
use strict; use MIME::Base64; require './Docs/UI/만들기/fbx_read.pl';
sub raw { open(my $f,'<:raw',$_[0]) or die "$_[0]: $!"; local $/; my $d=<$f>; die "LFS 포인터라 먼저 git lfs pull: $_[0]" if $d=~/^version https:\/\/git-lfs/; $d }
sub b { encode_base64(raw($_[0]),'') }
my $D='Docs/UI/만들기/'; my $U='Assets/_Project/Art/UI/'; my $E='Assets/_Project/Art/Env/Shop/'; my $T=raw($D.'뒤쪽구역_tpl.html');
my(@part,%tex); my %use=map{$_=>1}qw(Wall_Left Wall_Right Wall_Back Wall_Mid Floor_Hall Floor_Kitchen Floor_Back);
sub part { my($name,$mat,$v)=@_; if(@$v>45000){my $h=int(@$v/6)*3; part($name,$mat,[@$v[0..$h-1]]); return part($name,$mat,[@$v[$h..$#$v]])} (my $t=$mat)=~s/^M_/T_/; $tex{$t}=1; my(%i,@idx,$p,$n,$uv); my $c=0;
  for(@$v){ my $k=join ',',map{sprintf '%.4f',$_}@$_; if(!exists $i{$k}){$i{$k}=$c++; $p.=pack('s<3',map{int($_*2000+($_<0?-.5:.5))}@$_[0..2]); $n.=pack('c3',map{int($_*127)}@$_[3..5]); $uv.=pack('S<2',map{$_=$_<0?0:$_>1?1:$_;int($_*65535)}@$_[6,7])} push @idx,$i{$k} }
  die "$name 점이 너무 많음" if $c>65535; push @part,sprintf('{"n":"%s","t":"%s","p":"%s","m":"%s","u":"%s","i":"%s"}',$name,$t,map{encode_base64($_,'')}$p,$n,$uv,pack('S<*',@idx)) }
for my $g(read_fbx($E.'Env_Shop.fbx')){ next if !$use{$g->{name}}; if($g->{name} ne 'Floor_Hall'){part($g->{name},$g->{mat},$g->{v});next}
  my(@f,@post); for(my $i=0;$i<@{$g->{v}};$i+=3){my @t=@{$g->{v}}[$i..$i+2]; if(grep{$_->[1]>.03||abs($_->[0])>8.01||$_->[2]<-6.02||$_->[2]>14.6}@t){push @post,@t}else{push @f,@t}} part('Floor',$g->{mat},\@f); part('Posts',$g->{mat},\@post) }
for my $f(qw(ShopEntry Bar Bed BreadShelf ChopBlock FirewoodRack GuestTable MeatPrep VegPrep OvenTools Pantry PrepTable)){ part($f,$_->{mat},$_->{v}) for read_fbx("${E}Prop_$f.fbx") }
my %V=(BODY=>raw($D."뒤쪽구역_글.html"),CODE=>raw($D."뒤쪽구역_그리기.js").raw($D."뒤쪽구역_배치.js"),FONT=>b('Assets/_Project/Art/Fonts/Jua-Regular.ttf'),WITCH=>b($D.'첫날안내_마녀.png'),GUESTS=>b($D.'첫날안내_손님.png'),TORN=>b($U.'Paper/UI_PaperTorn.png'),BRONZE=>b($U.'Coins/UI_CoinBronze.png'),
  PARTS=>'['.join(',',@part).']',TEX=>'{'.join(',',map{"\"$_\":\"data:image/png;base64,".b($E.$_.'_Color.png').'"'}sort keys %tex).'}');
my @I=qw(Ham Turkey Tuna American Cheddar EggMayo Bacon Pepperoni Salami Chicken Mozzarella RoastBeef Lettuce Tomato Onion Cucumber Pickle Mayo GreenPepper HoneyMustard SweetChilli Olive Jalapeno Avocado);
$V{ICONS}=join('',map{".i-$_\{background-image:url(data:image/png;base64,".b($U."Icons/Ingredients/Icon_$_.png").")}"}@I);
1 while $T=~s{%%(BODY|CODE)%%}{$V{$1}}; $T=~s/%%([A-Z]+)%%/exists $V{$1}?$V{$1}:die "없는 자리: $1"/ge;
open(my $o,'>:raw','Docs/UI/뒤쪽구역_시안.html') or die; print $o $T; close $o; printf "%d KB, 조각 %d\n",length($T)/1024,scalar @part;
