using System;
using System.Drawing;
using System.Windows.Forms;
class Permission{
 public bool Allow,Remember,Share;
 public static Permission Ask(){
  using(var f=new Form()){
   f.Text=Desktop.Title+"  ·  启动设置";
   f.FormBorderStyle=FormBorderStyle.FixedDialog;
   f.StartPosition=FormStartPosition.CenterScreen;
   f.MaximizeBox=false;f.MinimizeBox=false;
   f.Font=new Font("Microsoft YaHei UI",14f,GraphicsUnit.Pixel);
   f.AutoScaleMode=AutoScaleMode.None;
   f.ClientSize=new Size(540,340);
   f.BackColor=Color.White;
   f.ForeColor=Color.FromArgb(28,51,44);
   f.Controls.Add(new Label{Text="允许启用叙事面板吗？",Location=new Point(24,22),Size=new Size(472,36),Font=new Font(f.Font.FontFamily,20f,FontStyle.Bold,GraphicsUnit.Pixel)});
   f.Controls.Add(new Label{Text="面板会读取本局的节点和选项，仅在本机显示路径和提示。\n打开百分比会联网查询本节点及可选项编号的汇总数据。\n你可以随时按 F8 展开或收起面板。",Location=new Point(26,70),Size=new Size(470,80)});
   var upload=new CheckBox{Text="仅本次分享已确认的选择、可选项编号及随机安装编号",Location=new Point(27,151),Size=new Size(490,32)};
   f.Controls.Add(upload);
   var remember=new CheckBox{Text="记住面板设置（不记住分享授权）",Location=new Point(27,190),Size=new Size(460,30)};
   f.Controls.Add(remember);
   f.Controls.Add(new Label{Text="启动时按住 Shift 可重新选择。",ForeColor=Color.DimGray,Location=new Point(26,227),Size=new Size(462,26)});
   var no=new Button{Text="仅运行游戏",DialogResult=DialogResult.Cancel,Location=new Point(220,271),Size=new Size(126,42),FlatStyle=FlatStyle.Flat};
   var yes=new Button{Text="启用面板",DialogResult=DialogResult.OK,Location=new Point(358,271),Size=new Size(132,42),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(40,73,62),ForeColor=Color.White};
   f.Controls.Add(no);f.Controls.Add(yes);f.CancelButton=no;
   var ok=f.ShowDialog()==DialogResult.OK;
   return new Permission{Allow=ok,Remember=remember.Checked,Share=ok&&upload.Checked};
  }
 }
}