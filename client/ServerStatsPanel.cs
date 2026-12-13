using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace FarmChunkClient
{
    internal sealed class ServerStatsPanel
    {
        private const string Request="FCS_StatsRequest_v1", Response="FCS_StatsResponse_v1";
        private const int Protocol=1;
        private readonly ConfigEntry<bool> integration;
        private readonly ConfigEntry<KeyboardShortcut> key;
        private readonly ManualLogSource log;
        private ZNet world;
        private ZRpc rpc;
        private bool visible,attempted,supported,disabled,pending,failed;
        private float sent,lastReply,next;
        private int nonce;
        private string body="";
        private Vector2 scroll;
        private GUIStyle heading,text,muted;
        internal ServerStatsPanel(ConfigFile config,ManualLogSource logger)
        {
            log=logger;
            integration=config.Bind("Server integration","Enabled",true,"Enable optional stats discovery on first opening the F2 panel. False sends no requests.");
            key=config.Bind("Keys","Server statistics",new KeyboardShortcut(KeyCode.F2),"Toggle the extra server farm panel alongside vanilla F2.");
        }
        private void Reset(ZNet net,ZRpc connection)
        {
            world=net;rpc=connection;visible=false;
            attempted=supported=disabled=pending=failed=false;
            sent=lastReply=next=0;body="";scroll=Vector2.zero;
            if(rpc!=null)
            {
                try { rpc.Register<ZPackage>(Response,Receive); }
                catch(Exception e) { failed=true;log.LogWarning("Optional server statistics: "+e.Message); }
            }
        }
        internal void Update()
        {
            try
            {
                var net=ZNet.instance;
                if(net==null || Player.m_localPlayer==null || ZNet.GetConnectionStatus()!=ZNet.ConnectionStatus.Connected)
                {
                    if(world!=null || rpc!=null || visible) Reset(null,null);
                    return;
                }
                ZRpc connection=null;
                if(integration.Value && !net.IsServer())
                    foreach(var peer in net.GetPeers())
                        if(peer.IsReady() && peer.m_rpc!=null) { connection=peer.m_rpc;break; }
                if(world!=net || rpc!=connection) Reset(net,connection);
                if(Chat.instance==null || !Chat.instance.HasFocus())
                {
                    if(key.Value.IsDown()) {visible=!visible;scroll=Vector2.zero;}
                    if(Input.GetKeyDown(KeyCode.Escape)) visible=false;
                }
                if(!integration.Value || !visible || rpc==null || disabled || failed) return;
                float now=Time.realtimeSinceStartup;
                if(pending && now-sent>=4f) { pending=false; supported=false; }
                // One discovery per connection. Only confirmed servers get periodic requests.
                if(!pending && (!attempted || supported && now>=next))
                {
                    attempted=true;pending=true;sent=now;next=now+10f;
                    var package=new ZPackage();
                    package.Write(Protocol);package.Write(++nonce);
                    rpc.Invoke(Request,package);
                }
            }
            catch(Exception e)
            {
                if(!failed) log.LogWarning("Optional server statistics: "+e.Message);
                failed=true;pending=false;
            }
        }
        private void Receive(ZRpc sender,ZPackage result)
        {
            if(sender!=rpc || !integration.Value || !attempted) return;
            try
            {
                if(result.ReadInt()!=Protocol || result.ReadInt()!=nonce) return;
                bool allowed=result.ReadBool();
                string value=result.ReadString();
                if(value.Length>24000) return;
                pending=false;disabled=!allowed;supported=allowed;
                body=allowed?value:"";lastReply=Time.realtimeSinceStartup;
            }
            catch(Exception e) { if(!failed) log.LogWarning("Optional server statistics response: "+e.Message);failed=true;pending=false; }
        }
        internal void Draw()
        {
            if(!visible || Player.m_localPlayer==null) return;
            if(heading==null)
            {
                heading=new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold,richText=false};
                heading.normal.textColor=new Color(.97f,.84f,.53f);
                text=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true,richText=false};
                text.normal.textColor=Color.white;
                muted=new GUIStyle(text){fontSize=12};
                muted.normal.textColor=new Color(.8f,.83f,.8f);
            }
            float w=Mathf.Min(440,Screen.width*.46f),h=Mathf.Min(560,Screen.height-140);
            if(w<150 || h<100) return;
            var rect=new Rect(Screen.width-w-18,90,w,h);
            var old=GUI.color;
            GUI.color=new Color(.08f,.095f,.08f,.98f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(new Rect(rect.x+12,rect.y+8,w-24,28),"FarmChunkServer",heading);
            string status;
            if(!integration.Value) status="Server integration disabled. Local tools remain available.";
            else if(world!=null && world.IsServer()) status="Local world — no dedicated farm server required.";
            else if(failed) status="Statistics unavailable. Local tools remain available.";
            else if(disabled) status="The server has disabled statistics sharing.";
            else if(pending && string.IsNullOrEmpty(body)) status="Checking for FarmChunkServer 0.2.0...";
            else if(!supported) status="No compatible server response. Local tools remain available.";
            else status="Connected • refreshed "+Mathf.Max(0,Mathf.FloorToInt(Time.realtimeSinceStartup-lastReply))+" s ago";
            GUI.Label(new Rect(rect.x+12,rect.y+40,w-24,42),status,muted);
            if(supported && !string.IsNullOrEmpty(body))
            {
                var area=new Rect(rect.x+10,rect.y+86,w-20,h-96);
                float contentW=area.width-22;
                float contentH=Mathf.Max(area.height-4,text.CalcHeight(new GUIContent(body),contentW)+8);
                scroll=GUI.BeginScrollView(area,scroll,new Rect(0,0,contentW,contentH));
                GUI.Label(new Rect(0,0,contentW,contentH),body,text);
                GUI.EndScrollView();
            }
            GUI.color=old;
        }
        internal void Dispose() { visible=false;rpc=null;world=null; }
    }
}
