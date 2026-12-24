namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P1Logic
    {
        private RaidBattle _battle;
        private int battleSample;
        protected override uint PartyHealth(int slot)
        {
            // Party generation visits only AI slots in ascending order, after the mechanics draw.
            if(slot==(Self==0?1:0))battleSample=RaidRecords.Samples[Random.Next(RaidRecords.Samples.Length)];
            return (uint)RaidRecords.Caps[battleSample][slot];
        }
        private void StartBattle()
        {
            if(!_host.FirewallEnabled||_host.PlayerActions.EncounterEntities!=EntityManager)
                throw new System.InvalidOperationException("请先进入本地离线练习，P1 数值结算未开启。");
            _battle=new RaidBattle(1,battleSample,Self,Immortal==1,Party,new[]{anchor},EntityManager,Scheduler,origin,Note,()=>
            {
                anchor.StopCasting();
                Note("欧米茄已锁血，P1 结束。判定提示 "+mistakes+" 次。");
                FinishTimeline();
            });
            var owner=Party[Self].Entity.Identity;
            _battle.IsOwnPet=c=>_host.PlayerActions.Entities?.FindActor(c)?.PetOwner==owner;
            _battle.Start();
        }
    }
    internal sealed partial class P2Logic
    {
        private RaidBattle _battle;
        private int battleSample;
        protected override uint PartyHealth(int slot)
        {
            if(slot==(Self==0?1:0))battleSample=RaidRecords.Samples[Random.Next(RaidRecords.Samples.Length)];
            return (uint)RaidRecords.Caps[battleSample][slot];
        }
        private void StartBattle()
        {
            if(!_host.FirewallEnabled||_host.PlayerActions.EncounterEntities!=EntityManager)
                throw new System.InvalidOperationException("请先进入本地离线练习，P2 数值结算未开启。");
            _battle=new RaidBattle(2,battleSample,Self,Immortal==1,Party,_twins,EntityManager,Scheduler,_origin,Note,null);
            var owner=Party[Self].Entity.Identity;
            _battle.IsOwnPet=c=>_host.PlayerActions.Entities?.FindActor(c)?.PetOwner==owner;
            _battle.Start();
        }
    }
}
