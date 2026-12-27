namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        // Original validated plant/model sockets, not collision items.
        static readonly Mount[][][] PlantPlacements =
        {
            new Mount[][]
            {
                new Mount[] // aisle
                {
                    new("PT_ServerShell"),
                    new("PT_ServerCabinet",-3.89f,0f,2.025f),
                    new("PT_ServerCabinet",-2.53f,0f,2.025f),
                    new("PT_ServerCabinet",-1.11f,0f,2.025f),
                    new("UG_ServiceDoor",0.97f,0f,2.43f),
                    new("PT_Cooler",3.65f,0f,2.02f),
                    new("PT_CableTray",-2.43f,4.27f,2.245f),
                    new("UG_StripLight",3.39f,4.56f,2.28f),
                    new("UG_Vent",3.54f,3.38f,2.35f),
                },
                new Mount[] // crossconnect
                {
                    new("PT_ServerShell"),
                    new("PT_PatchCabinet",-3.87f,0f,2.024f),
                    new("PT_ServerCabinet",-2.09f,0f,2.027f),
                    new("PT_OperationsDesk",1.45f,0f,2.02f),
                    new("PT_ServicePanel",4.31f,2.19f,2.28f),
                    new("PT_CableTray",-2.48f,4.28f,2.245f),
                    new("UG_StripLight",2.66f,4.59f,2.28f),
                    new("PT_ServiceDuct",3.61f,3.29f,2.245f),
                },
                new Mount[] // coolpower
                {
                    new("PT_ServerShell"),
                    new("PT_Cooler",-3.78f,0f,2.02f),
                    new("PT_Cooler",-1.87f,0f,2.02f),
                    new("PT_PatchCabinet",1.82f,0f,2.026f),
                    new("UG_ServiceDoor",4.21f,0f,2.43f),
                    new("UG_Vent",-2.77f,3.21f,2.35f),
                    new("PT_CableTray",0.02f,4.49f,2.22f),
                    new("UG_StripLight",-3.64f,5.035f,2.27f),
                },
                new Mount[] // console
                {
                    new("PT_ServerShell"),
                    new("PT_OperationsDesk",-2.67f,0f,2.02f),
                    new("PT_PatchCabinet",0.21f,0f,2.022f),
                    new("PT_Cooler",3.53f,0f,2.02f),
                    new("PT_ServicePanel",-4.83f,2.37f,2.3f),
                    new("PT_ServiceDuct",2.49f,3.95f,2.245f),
                    new("UG_StripLight",-3.46f,4.51f,2.29f),
                },
            },
            new Mount[][]
            {
                new Mount[] // pressure
                {
                    new("PT_PlantShell"),
                    new("PT_PumpSkid",-3.31f,0f,2.015f),
                    new("PT_HeatTank",2.57f,0f,2.03f),
                    new("PT_ServiceCart",4.66f,0f,2.06f),
                    new("UG_ServiceDoor",0.22f,0f,2.43f),
                    new("PT_ValveRail",-2.76f,3.42f,2.305f),
                    new("UG_StripLight",2.97f,4.58f,2.28f),
                },
                new Mount[] // workshop
                {
                    new("PT_PlantShell"),
                    new("PT_ToolBench",-3.62f,0f,2.007f),
                    new("PT_ToolLocker",-1.69f,0f,2.047f),
                    new("PT_ServiceCart",1.21f,0f,2.06f),
                    new("PT_ServicePanel",-3.45f,2.36f,2.28f),
                    new("UG_ServiceDoor",3.83f,0f,2.43f),
                    new("PT_ValveRail",1.54f,4.09f,2.305f),
                    new("UG_StripLight",-3.56f,4.69f,2.28f),
                },
                new Mount[] // thermal
                {
                    new("PT_PlantShell"),
                    new("PT_HeatTank",-3.49f,0f,2.03f),
                    new("PT_PumpSkid",1.01f,0f,2.014f),
                    new("PT_ToolLocker",4.35f,0f,2.047f),
                    new("PT_ValveRail",-2.68f,3.5f,2.305f),
                    new("PT_ServiceDuct",2.94f,4.03f,2.245f),
                    new("UG_StripLight",-3.38f,4.67f,2.28f),
                    new("UG_StripLight",3.52f,4.8f,2.28f),
                },
                new Mount[] // repair
                {
                    new("PT_PlantShell"),
                    new("PT_ToolBench",3.73f,0f,2.009f),
                    new("PT_ServiceCart",-1.24f,0f,2.045f),
                    new("PT_HeatTank",0.84f,0f,2.022f),
                    new("UG_ServiceDoor",-3.62f,0f,2.43f),
                    new("PT_ServicePanel",3.37f,2.58f,2.28f),
                    new("PT_ServiceDuct",-2.92f,3.93f,2.245f),
                    new("UG_StripLight",3.58f,4.64f,2.28f),
                },
            },
        };
    }
}
