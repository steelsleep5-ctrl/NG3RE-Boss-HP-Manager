using System;
using System.Linq;
public class Boss {
 public readonly int Key,Category;
 public readonly string Zh,En;
 public int Max {get{return Key==19?100:200;}}
 public Boss(int k,int c,string zh,string en){Key=k;Category=c;Zh=zh;En=en;}
 public static readonly Boss[] List={
 new Boss(76,0,"Doku","Doku"),
 new Boss(53,0,"幻心","Genshin"),
 new Boss(54,0,"魔化幻心","Fiend Genshin"),
 new Boss(73,0,"Alma","Alma"),
 new Boss(75,0,"牛魔王","Marbus"),
 new Boss(51,0,"雷神","Alexei"),
 new Boss(74,0,"火神","Zedonius"),
 new Boss(59,0,"风神","Volf"),
 new Boss(56,0,"血神","Elizébet"),
 new Boss(10,1,"假面导师 Ⅰ","Regent I"),
 new Boss(66,1,"假面导师 Ⅱ","Regent II"),
 new Boss(67,1,"假面导师 Ⅲ","Regent III"),
 new Boss(11,1,"西奥多","Theodore"),
 new Boss(12,1,"西奥多 · 合作变体","Theodore · co-op"),
 new Boss(34,1,"伪龙","Epigonos"),
 new Boss(35,1,"伪龙 · 最终形态","Epigonos · final"),
 new Boss(40,1,"原型神","Prototype God"),
 new Boss(48,1,"克里夫","Cliff"),
 new Boss(69,1,"最终女神","Goddess"),
 new Boss(27,2,"武装直升机","Gunship"),
 new Boss(28,2,"霸王龙","T-Rex"),
 new Boss(37,2,"御婆","Obaba"),
 new Boss(44,2,"LOA 会长 Ⅰ","Chairman I"),
 new Boss(46,2,"LOA 会长 Ⅱ","Chairman II"),
 new Boss(8,3,"蜘蛛坦克","Spider Tank"),
 new Boss(19,3,"蜘蛛坦克 · 特殊变体","Tank · special"),
 new Boss(26,3,"直升机 · 侧机枪","Gunship · wing gun"),
 new Boss(42,3,"直升机 · 主机枪","Gunship · main gun"),
 new Boss(68,3,"会长座机 · 侧机枪","CEO · wing gun"),
 new Boss(78,3,"量产原型神 Ⅰ","Production type I"),
 new Boss(81,3,"量产原型神 Ⅱ","Production type II"),
 new Boss(82,3,"量产原型神 Ⅲ","Production type III"),
 new Boss(55,3,"高阶魔神兵","High Vangelf")};
 public static string Format(int[] values,int percent){return String.Join(" / ",values.Select(v=>Engine.Scale(v,percent).ToString("N0")));}
}
