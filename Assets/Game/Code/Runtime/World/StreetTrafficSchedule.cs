namespace RecycleKnight.Prototype
{
    // Independent per-lane vehicle cycles avoid locking a fleet index to a lane index.
    public sealed class StreetTrafficSchedule
    {
        private readonly int[] vehicles;
        private readonly int vehicleCount;
        private int nextLane;
        public int LaneCount=>vehicles.Length;
        public int VehicleCount=>vehicleCount;
        public StreetTrafficSchedule(int laneCount,int fleetCount,int taxiIndex)
        {
            vehicleCount=System.Math.Max(1,fleetCount);
            vehicles=new int[System.Math.Max(1,laneCount)];
            for(int lane=0;lane<vehicles.Length;lane++)
                vehicles[lane]=lane<2&&taxiIndex>=0?taxiIndex:(lane+vehicleCount-1)%vehicleCount;
        }
        public int LaneCandidate(int attempt)=>(nextLane+attempt)%vehicles.Length;
        public int VehicleFor(int lane)=>vehicles[lane];
        public void Commit(int lane)
        {
            vehicles[lane]=(vehicles[lane]+1)%vehicleCount;
            nextLane=(lane+1)%vehicles.Length;
        }
    }
}
