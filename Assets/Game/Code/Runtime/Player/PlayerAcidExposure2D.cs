using System.Collections.Generic;
using UnityEngine;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(PlayerHealth2D),typeof(Collider2D))]
    public sealed class PlayerAcidExposure2D : MonoBehaviour
    {
        private readonly HashSet<AcidPool2D> contacts=new HashSet<AcidPool2D>();
        private PlayerHealth2D health;
        private Collider2D footprint;
        private float cooldown,poisonedUntil;
        // True while standing in harmful acid and briefly after leaving it (drives the green poison feedback).
        public bool IsPoisoned=>Time.time<poisonedUntil;
        public int ActiveContacts=>contacts.Count;
        public float Cooldown=>cooldown;
        private void Awake()
        {
            health=GetComponent<PlayerHealth2D>();footprint=GetComponent<Collider2D>();
            if(GetComponent<PlayerPoisonFeedback2D>()==null)gameObject.AddComponent<PlayerPoisonFeedback2D>();
        }
        public void Contact(AcidPool2D pool){if(pool!=null)contacts.Add(pool);}
        public void Leave(AcidPool2D pool)=>contacts.Remove(pool);
        private void Update()=>Tick(Time.deltaTime);
        public void Tick(float elapsed)
        {
            if(GameFlowUI.IsBlockingGameplay||Time.timeScale<=0||health==null||health.IsDefeated)return;
            cooldown=Mathf.Max(0,cooldown-Mathf.Max(0,elapsed));
            contacts.RemoveWhere(pool=>pool==null||!pool.Touches(footprint));
            int damage=0;foreach(var pool in contacts)damage=Mathf.Max(damage,pool.CurrentDamage);
            if(damage>0)poisonedUntil=Mathf.Max(poisonedUntil,Time.time+.6f);
            if(damage<=0||cooldown>0)return;
            cooldown=1f;poisonedUntil=Time.time+1.2f;health.TakeDamage(damage,null,true);
        }
        private void OnDisable()=>contacts.Clear();
    }
}
