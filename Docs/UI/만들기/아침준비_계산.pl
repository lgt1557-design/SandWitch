# 하루에 재료를 얼마나 쓰고 값이 얼마인지 잰다. LunchRules, PlaytestRules, 메뉴의 값을 옮겨 적고 KeyPlan을 간단히 흉내 냈다. (perl Docs/UI/만들기/아침준비_계산.pl)
use strict; use List::Util qw(sum shuffle max min); srand(7);
my %P=(Ham=>600,Turkey=>900,Tuna=>900,American=>450,Cheddar=>750,EggMayo=>600,Bacon=>900,Pepperoni=>450,Salami=>450,Chicken=>900,Mozzarella=>600,RoastBeef=>1500,Lettuce=>150,Tomato=>300,Onion=>150,Cucumber=>150,Pickle=>150,Mayo=>150,GreenPepper=>150,HoneyMustard=>150,SweetChilli=>150,Olive=>150,Jalapeno=>150,Avocado=>600);
my @K=split//,'QWEASDZXCRFV'; my %pos=(Q=>[0,0],W=>[1,0],E=>[2,0],R=>[3,0],A=>[.25,1],S=>[1.25,1],D=>[2.25,1],F=>[3.25,1],Z=>[.75,2],X=>[1.75,2],C=>[2.75,2],V=>[3.75,2]);
my @M=qw(Ham Turkey Tuna American Cheddar EggMayo Bacon Pepperoni Salami Chicken Mozzarella RoastBeef); my @V=qw(Lettuce Tomato Onion Cucumber Pickle Mayo GreenPepper HoneyMustard SweetChilli Olive Jalapeno Avocado);
my(%key,%share,%z); for my $z(0,1){my @l=$z?@V:@M; for(0..11){$key{$l[$_]}=$K[$_];$z{$l[$_]}=$z;$share{$l[$_]}=$_>8?.4/3:.6/9}}
my @menu=map{my($p,@r)=split;{p=>$p,r=>{@r}}}('7000 Ham 4 American 2 Cucumber 2 Lettuce 2 Pickle 3 Tomato 1 Onion 2 Mayo 1','8500 Turkey 4 American 2 Avocado 2 Tomato 2 Cucumber 1 Lettuce 3 GreenPepper 2 SweetChilli 1','8500 Bacon 4 Cheddar 2 Tomato 3 Lettuce 2 Pickle 1 Onion 2 HoneyMustard 1 Mayo 1','6500 Tuna 2 American 2 Onion 2 Cucumber 3 Lettuce 1 Pickle 2 Mayo 2','5000 EggMayo 3 American 1 Lettuce 2 Pickle 1 Tomato 2 Mayo 2','8500 Ham 2 Pepperoni 3 Salami 3 American 2 GreenPepper 2 Pickle 3 Tomato 2 Onion 1 Lettuce 1 SweetChilli 2','7000 Chicken 3 Mozzarella 2 Jalapeno 2 Lettuce 3 Onion 1 Tomato 2 HoneyMustard 1','5500 Mozzarella 2 Cucumber 2 GreenPepper 3 Olive 2 Avocado 1 Tomato 3 Lettuce 2 Onion 2 HoneyMustard 1','8500 Pepperoni 4 Salami 4 Mozzarella 2 Olive 2 Jalapeno 3 Onion 2 Tomato 1 GreenPepper 2 SweetChilli 2');
my @pic=qw(QWERFVCXZAQ QWERFDSAZXCV ZAQWERFV QAZXCVFR ZXSDER QWSDCV SDEWQAZXCVFR QAZXSWEDCVFR ZAQWERFDS ZAWEFVCXZ);
my(%c,@t);
sub need{my($i,$pl)=@_;$share{$i}*($t[$z{$i}]+10)-$c{$i}-($pl||0)}
sub dist{my($a,$b)=map{$pos{$key{$_}}}@_;sqrt(($a->[0]-$b->[0])**2+($a->[1]-$b->[1])**2)}
sub ri{$_[0]+int rand($_[1]-$_[0]+1)}
sub pick{my($n,@f)=@_;my @p;while(@p<$n&&@f){my %s=map{my $i=$_;$i=>need($i)+rand(.4)-(@p?.15*min(map{dist($_,$i)}@p):0)}@f;my($b)=sort{$s{$b}<=>$s{$a}}@f;push@p,$b;@f=grep{$_ ne $b}@f}@p}
sub order{my $s=shift;my @c=(shuffle @menu)[0..2];my %n;for my $m(@c){$n{$m}=sum map{need($_)*$m->{r}{$_}}keys%{$m->{r}}}my($m)=sort{$n{$b}<=>$n{$a}}@c;my %a=%{$m->{r}};my $p=$m->{p};
 if($s==3){for my $l(\@M,\@V){for(pick(ri(1,2),grep{!$a{$_}}@$l)){$a{$_}=ri(1,3);$p+=$P{$_}*$a{$_}}}}
 elsif($s==4){%a=();for my $l(\@M,\@V){my @k=pick(ri(4,7),@$l);my %b=map{$_=>1}@k;my $left=max(scalar@k,ri(6,12))-@k;while($left-->0){my @o=grep{$b{$_}<2}@k or last;my %s=map{$_=>need($_,$b{$_})+rand .4}@o;my($x)=sort{$s{$b}<=>$s{$a}}@o;$b{$x}++}@a{keys%b}=values%b}$p=sum map{$P{$_}*$a{$_}}keys%a}
 elsif($s==5){%a=();for my $l(\@M,\@V){my %r=map{$key{$_}=>$_}@$l;$a{$r{$_}}++ for split//,$pic[rand@pic]}}
 elsif($s==6){%a=();for my $l(\@M,\@V){my @k=pick(3,@$l);my $b=int rand 3;$a{$k[$_]}=$_==$b?ri(6,9):ri(1,2) for 0..2}}
 elsif($s==7){%a=();for my $l(\@M,\@V){$a{$_}=ri(1,2) for pick(4,@$l)}}
 for(keys%a){$c{$_}+=$a{$_};$t[$z{$_}]+=$a{$_}}($p/10,\%a)}
my $D=3000;my(%use,%mx,%has,$ord,$val,$cost,$units,%over,@dc,%hv);
for(1..$D){%c=();@t=(0,0);my @b;my %d;my $dc=0;for(1..31){@b=shuffle(0,0,2,2,3,4,5,5,5,6,6,7,7) unless @b;my($p,$a)=order(shift@b);$ord++;$val+=$p;for(keys%$a){$d{$_}+=$a->{$_};$units+=$a->{$_};$dc+=$a->{$_}*$P{$_}/30;$has{$_}++;$hv{$_}+=$p}}
 push@dc,$dc;$cost+=$dc;for(keys%P){$use{$_}+=$d{$_};$mx{$_}=max($mx{$_}||0,$d{$_});$over{$_}++if $d{$_}>30}}
@dc=sort{$a<=>$b}@dc;printf "avg price %.0f, cost/order %.0f, units/order %.1f, day value %.0f, day cost %.0f (5%%~95%% %.0f~%.0f)\n",$val/$ord,$cost/$ord,$units/$ord,$val/$D,$cost/$D,$dc[$D*.05],$dc[$D*.95];
printf "%-13s use/day %.0f max %d, orders with %.0f%%, value share %.0f, days>30: %.0f%%\n",$_,$use{$_}/$D,$mx{$_},100*$has{$_}/$ord,$hv{$_}/$D,100*($over{$_}||0)/$D for @M,@V;
