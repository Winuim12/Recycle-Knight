using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Actor-footprint routes for authored campus paths, with no scenery or player teleports.
    public sealed class GuideRoute2D
    {
        private readonly Transform actor,player;
        private readonly Vector2 offset,size;
        private readonly PlayerMovement2D playerMovement;
        public GuideRoute2D(Transform guide,Transform followedPlayer)
        {
            actor=guide;player=followedPlayer;var collider=guide.GetComponent<Collider2D>();
            playerMovement=followedPlayer!=null?followedPlayer.GetComponent<PlayerMovement2D>():null;
            offset=collider!=null?(Vector2)(collider.bounds.center-guide.position):Vector2.zero;
            size=collider!=null?(Vector2)collider.bounds.size+Vector2.one*.04f:new Vector2(.28f,.28f);
        }
        private bool Ignore(Collider2D collider,bool ignorePlayer)=>collider.isTrigger||collider.transform.IsChildOf(actor)||
            ignorePlayer&&player!=null&&collider.transform.IsChildOf(player);
        public bool Clear(Vector3 point,bool ignorePlayer=true)
        {
            foreach(var c in Physics2D.OverlapBoxAll((Vector2)point+offset,size,0,~0))if(!Ignore(c,ignorePlayer))return false;
            return true;
        }
        private bool EdgeClear(Vector3 from,Vector3 to,bool ignorePlayer)
        {
            Vector2 delta=to-from;if(delta.sqrMagnitude<.000001f)return Clear(to,ignorePlayer);
            // Check the destination explicitly as casts may omit initial overlaps.
            if(!Clear(to,ignorePlayer))return false;
            foreach(var hit in Physics2D.BoxCastAll((Vector2)from+offset,size,0,delta.normalized,delta.magnitude,~0))
                if(!Ignore(hit.collider,ignorePlayer))return false;
            return true;
        }
        public bool FindFree(Vector3 desired,out Vector3 result)
        {
            if(Clear(desired)){result=desired;return true;}
            for(int ring=1;ring<=4;ring++)for(int i=0;i<16;i++)
            {
                var p=desired+new Vector3(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*ring*.15f;
                if(Clear(p)){result=p;return true;}
            }
            result=desired;return false;
        }
        public IEnumerator Walk(Vector3 destination,Func<bool> paused,Action<bool> finished,float speed=-1)
        {
            Physics2D.SyncTransforms();
            const float cell=.25f;var origin=actor.position;
            if(!FindFree(destination,out var goal)){finished(false);yield break;}
            Vector2Int Cell(Vector3 p)=>new Vector2Int(Mathf.RoundToInt((p.x-origin.x)/cell),Mathf.RoundToInt((p.y-origin.y)/cell));
            Vector3 Point(Vector2Int p)=>origin+new Vector3(p.x*cell,p.y*cell,0);
            var end=Cell(goal);bool endReady=Clear(Point(end))&&EdgeClear(Point(end),goal,true);
            for(int ring=1;!endReady&&ring<=4;ring++)for(int x=-ring;x<=ring&&!endReady;x++)for(int y=-ring;y<=ring&&!endReady;y++)
            {
                var candidate=Cell(goal)+new Vector2Int(x,y);
                if(Clear(Point(candidate))&&EdgeClear(Point(candidate),goal,true)){end=candidate;endReady=true;}
            }
            if(!endReady){finished(false);yield break;}
            int minX=Mathf.Min(0,end.x)-28,maxX=Mathf.Max(0,end.x)+28,minY=Mathf.Min(0,end.y)-28,maxY=Mathf.Max(0,end.y)+28;
            var queue=new Queue<Vector2Int>();var seen=new HashSet<Vector2Int>();var previous=new Dictionary<Vector2Int,Vector2Int>();
            queue.Enqueue(Vector2Int.zero);seen.Add(Vector2Int.zero);bool found=false;int examined=0;
            var directions=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
            while(queue.Count>0&&examined<50000)
            {
                var here=queue.Dequeue();if(here==end){found=true;break;}
                foreach(var direction in directions)
                {
                    var next=here+direction;
                    if(next.x<minX||next.x>maxX||next.y<minY||next.y>maxY||seen.Contains(next))continue;
                    if(!Clear(Point(next))||!EdgeClear(Point(here),Point(next),true))continue;
                    seen.Add(next);previous[next]=here;queue.Enqueue(next);
                }
                if(++examined%160==0){yield return null;while(paused())yield return null;}
            }
            if(!found){finished(false);yield break;}
            var route=new List<Vector3>();var node=end;
            while(node!=Vector2Int.zero){route.Add(Point(node));node=previous[node];}route.Reverse();
            if(!EdgeClear(Point(end),goal,true)){finished(false);yield break;}
            route.Add(goal);float stalled=0;
            foreach(var waypoint in route)
            {
                while(actor!=null&&Vector2.Distance(actor.position,waypoint)>.02f)
                {
                    if(!paused())
                    {
                        float walkingSpeed=playerMovement!=null?playerMovement.MoveSpeed:speed>=0?speed:5f;
                        var next=Vector3.MoveTowards(actor.position,waypoint,walkingSpeed*Time.deltaTime);
                        if(EdgeClear(actor.position,next,false)){actor.position=next;Physics2D.SyncTransforms();stalled=0;}
                        else if((stalled+=Time.deltaTime)>5){finished(false);yield break;}
                    }
                    yield return null;
                }
            }
            finished(actor!=null);
        }
    }
}
