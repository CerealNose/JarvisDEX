using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;

public partial class WifiWindow
{
    public Action<Dictionary<string,string>,Dictionary<string,BitmapImage>> CatalogChanged;
    public Action<string> Feedback;
    Dictionary<string,string> labels;
    Dictionary<string,BitmapImage> images;
    static readonly UTF8Encoding Utf8 = new(false,true);
    public bool ShowingScreen => preview.Source!=null;

    public async Task RequestApp(string id)
    {
        if(!linked) return;
        await Write(9,Utf8.GetBytes(id));
    }
    void ClearCatalog()
    {
        labels=null;images=null;
        CatalogChanged?.Invoke(null,null);
    }
    void StartCatalog()
    {
        labels=new(); images=new();
        info.Text="Receiving your Android desktop…";
    }
    void AddIcon(byte[] data)
    {
        if(labels==null||data.Length<32||data.Length>160000||labels.Count>=1500)throw new InvalidDataException();
        int il=BinaryPrimitives.ReadUInt16BigEndian(data),nl=BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(2));
        int offset=4+il+nl;
        if(il==0||il>255||nl==0||nl>1024||offset+24>data.Length)throw new InvalidDataException();
        string id=Utf8.GetString(data,4,il);
        if(!Regex.IsMatch(id,@"\A[A-Za-z0-9_.]+\z"))return;
        string name=Regex.Replace(Utf8.GetString(data,4+il,nl),@"[\p{Cc}\u202a-\u202e\u2066-\u2069]"," ").Trim();
        if(name.Length==0)return;
        var png=data.AsSpan(offset);
        if(!png.StartsWith(new byte[]{137,80,78,71,13,10,26,10})||
            BinaryPrimitives.ReadInt32BigEndian(png[16..])!=144||
            BinaryPrimitives.ReadInt32BigEndian(png[20..])!=144)throw new InvalidDataException();
        images[id]=Bitmap(png.ToArray());
        labels[id]=name;
        if(labels.Count%20==0) info.Text="Received "+labels.Count+" app icons…";
    }
    void EndCatalog()
    {
        if(labels==null)throw new InvalidDataException();
        info.Text=labels.Count+" apps received. Keep JarvisDEX in front on Android to open shortcuts.";
        Diagnostic("Wi-Fi catalog: "+labels.Count+" names, "+images.Count+" decoded icons");
        CatalogChanged?.Invoke(labels,images);
        labels=null;images=null;
    }
}

public partial class PanelWindow
{
    bool PhoneApps => wireless && apps.Count>0 && wifi?.Paired==true;
    readonly string wifiPinsPath=Path.Combine(prefs,"wifi-pins.txt");
    List<string> usbPins;
    void SetPhoneApps(Dictionary<string,string> names,Dictionary<string,BitmapImage> pictures)
    {
        if(!wireless)return;
        ResetPanes();apps=names??new();icons=pictures??new();
        if(PhoneApps){
            usbPins??=pins;
            string[] layout={"com.android.chrome","com.google.android.apps.nbu.files","com.google.android.apps.photos",
                "com.google.android.calculator","com.google.android.apps.docs","com.android.vending",
                "com.google.android.calendar","com.google.android.deskclock","com.google.android.contacts",
                "com.android.settings","com.google.android.gm","com.google.android.apps.maps"};
            pins=File.Exists(wifiPinsPath)?File.ReadAllLines(wifiPinsPath).Distinct().ToList():
                layout.Where(apps.ContainsKey).Concat(apps.Keys.OrderBy(k=>apps[k])).Distinct().Take(12).ToList();
            FrameBox.Visibility=Visibility.Collapsed;
            Toast.Visibility=Visibility.Collapsed;
        }else if(usbPins!=null){
            pins=usbPins;usbPins=null;
        }
        HideStart();Query.Clear();view=All;ConfigureMode();Draw();
    }
    async Task OpenPhoneApp(string id,bool retry=false)
    {
        if(!PhoneApps||!apps.ContainsKey(id))return;
        if(!retry && panes.ContainsKey(id)){
            FocusPane(id);if(livePane==id)return;
        }
        if(pendingLaunch!=null){Say("Waiting for your phone…");return;}
        pendingLaunch=id;
        try{await wifi.RequestApp(id);}
        catch(IOException){pendingLaunch=null;Say("Connection lost. Pair your phone again.");}
        catch(ObjectDisposedException){pendingLaunch=null;Say("Phone disconnected.");}
    }
}
