using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

public partial class PanelWindow
{
    sealed class AppPane
    {
        public Border Box;
        public Image Screen = new() { Stretch=Stretch.Uniform };
        public TextBlock Status = new() { Margin=new Thickness(10,6,24,6), FontSize=12 };
        public StackPanel Prompt = new() { VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(24) };
        public Rect Normal;
        public bool Full;
    }
    readonly Dictionary<string,AppPane> panes=new();
    string livePane, pendingLaunch;
    int front;
    void Fit(AppPane p)
    {
        double w=WindowsLayer.ActualWidth,h=WindowsLayer.ActualHeight;
        if(w<300||h<240)return;
        var r=p.Normal;
        var box=p.Box;
        box.Width=p.Full?w:Math.Clamp(r.Width,300,w);
        box.Height=p.Full?h:Math.Clamp(r.Height,240,h);
        Canvas.SetLeft(box,Math.Clamp(r.X,0,w-box.Width));
        Canvas.SetTop(box,Math.Clamp(r.Y,0,h-box.Height));
        if(!p.Full)p.Normal=new Rect(Canvas.GetLeft(box),Canvas.GetTop(box),box.Width,box.Height);
    }
    void FitAll(object sender,SizeChangedEventArgs e){foreach(var p in panes.Values)Fit(p);}
    void ResetPanes()
    {
        WindowsLayer.Children.Clear();panes.Clear();livePane=pendingLaunch=null;
    }
    void ClosePane(string key)
    {
        if(!panes.Remove(key,out var p))return;
        WindowsLayer.Children.Remove(p.Box);
        if(livePane==key){livePane=null;if(wifi?.ShowingScreen==true)Say("Still sharing. Tap Stop sharing on your phone to end the stream.");}
        Draw();
    }
    void RenderStream(ImageSource frame)
    {
        if(livePane==null||!panes.TryGetValue(livePane,out var p))return;
        bool changed=(p.Screen.Source==null)!=(frame==null);
        p.Screen.Source=frame;
        p.Prompt.Visibility=frame==null?Visibility.Visible:Visibility.Collapsed;
        p.Status.Text=frame==null?"Waiting for screen sharing":"Live phone view  •  Use phone for input";
        if(changed)WifiWindow.LogPane(frame!=null);
    }
    void FocusPane(string key)
    {
        var p=panes[key];
        HideStart();FrameBox.Visibility=Visibility.Collapsed;
        p.Box.Visibility=Visibility.Visible;Panel.SetZIndex(p.Box,++front);
    }
    void LaunchResult(string message)
    {
        var key=pendingLaunch;pendingLaunch=null;
        if(key==null||!PhoneApps||!apps.ContainsKey(key))return;
        if(message!="Opened on phone"){Say(message);return;}
        if(livePane!=null && livePane!=key){
            RenderStream(null);panes[livePane].Status.Text="Paused  •  One live phone view";
        }
        if(!panes.ContainsKey(key))CreatePane(key);
        livePane=key;FocusPane(key);RenderStream(null);Draw();
    }
    void CreatePane(string key)
    {
        double offset=panes.Count%5*28;
        var p=new AppPane { Normal=new Rect(Math.Max(340,(WindowsLayer.ActualWidth-360)/2)+offset,12+offset,360,Math.Min(760,WindowsLayer.ActualHeight-26)) };
        var body=new DockPanel();
        p.Box=new Border{Background=ColorOf("#101424"),BorderBrush=ColorOf("#7988AE"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Child=body};
        void Add(UIElement child,System.Windows.Controls.Dock side){DockPanel.SetDock(child,side);body.Children.Add(child);}
        var bar=new DockPanel{Height=42,Margin=new Thickness(10,0,4,0)};
        Add(bar,System.Windows.Controls.Dock.Top);
        void Control(string symbol,string label,Action action){
            var b=new Button{Content=symbol,ToolTip=label,Width=36,Height=34,Padding=new Thickness(0),FontFamily=new FontFamily("Segoe MDL2 Assets")};
            System.Windows.Automation.AutomationProperties.SetName(b,label);
            b.Click+=(_,_)=>action();DockPanel.SetDock(b,System.Windows.Controls.Dock.Right);bar.Children.Add(b);
        }
        void Expand(){p.Full=!p.Full;Fit(p);}
        Control("\uE8BB","Close view",()=>ClosePane(key));
        Control("\uE922","Maximize or restore view",Expand);
        Control("\uE921","Minimize view",()=>p.Box.Visibility=Visibility.Collapsed);
        bar.Children.Add(IconFor(key,24));
        var title=new Grid();
        title.Children.Add(new TextBlock{Text=apps[key],Margin=new Thickness(9,0,0,0),VerticalAlignment=VerticalAlignment.Center,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis});
        var move=new Thumb{Opacity=0,Cursor=Cursors.SizeAll};
        move.DragDelta+=(_,e)=>{if(!p.Full){p.Normal.Offset(e.HorizontalChange,e.VerticalChange);Fit(p);}};
        move.MouseDoubleClick+=(_,_)=>Expand();
        title.Children.Add(move);bar.Children.Add(title);
        var foot=new Grid();
        foot.Children.Add(p.Status);
        var grip=new Thumb{HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Width=20,Height=20,Opacity=0,Cursor=Cursors.SizeNWSE};
        foot.Children.Add(new TextBlock{Text="◢",Foreground=ColorOf("#818BAA"),HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(5)});
        grip.DragDelta+=(_,e)=>{if(!p.Full){p.Normal.Width=Math.Max(300,p.Normal.Width+e.HorizontalChange);p.Normal.Height=Math.Max(240,p.Normal.Height+e.VerticalChange);Fit(p);}};
        foot.Children.Add(grip);Add(foot,System.Windows.Controls.Dock.Bottom);
        var content=new Grid{Background=Brushes.Black};body.Children.Add(content);
        content.Children.Add(p.Screen);content.Children.Add(p.Prompt);
        p.Prompt.Children.Add(IconFor(key,48));
        p.Prompt.Children.Add(new TextBlock{Text="In JarvisDEX on your phone, tap Share screen. Choose "+apps[key]+" if offered, or share your entire screen and open the app again.",TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,12)});
        var retry=new Button{Content="Open on phone",Background=ColorOf("#384981"),HorizontalAlignment=HorizontalAlignment.Center};
        retry.Click+=async(_,_)=>await OpenPhoneApp(key,true);p.Prompt.Children.Add(retry);
        p.Box.PreviewMouseDown+=(_,_)=>FocusPane(key);
        panes.Add(key,p);WindowsLayer.Children.Add(p.Box);Fit(p);
    }
}
public partial class WifiWindow
{
    public Action<ImageSource> StreamChanged;
    public static void LogPane(bool active)=>Diagnostic(active?"Live frame displayed in app window":"App window cleared");
}

