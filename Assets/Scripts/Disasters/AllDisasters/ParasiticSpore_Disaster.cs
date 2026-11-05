using System.Collections.Generic;
using UnityEngine;

public class ParasiticSpore_Disaster : DisasterBase
{
    public override DisasterType type => DisasterType.ParasiticSpore;

    public override string DisasterName => "寄生孢子";
    public override string Description => $"灾难剩余{DisplayRemainDays}天：植物成熟时，周围8格随机空地生长出孢子。";
    public override bool IsInstant => false;

    public override int RemainDays { get; set; } = 3;

    public override int DurationDays => 3;

    public override void Activate()
    {
        base.Activate();
        MainPlaying.Instance.eventAggregator.Subscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
        MainPlaying.Instance.eventAggregator.Subscribe<PlantMaturingEventArgs>(OnPlantMaturing);
    }

    private void OnAfterDayStart(AfterOneDayStartEventArgs args)
    {
        RemainDays--;
        if (RemainDays < 0)
        {
            MainPlaying.Instance.eventAggregator.Unsubscribe<AfterOneDayStartEventArgs>(OnAfterDayStart);
            MainPlaying.Instance.eventAggregator.Unsubscribe<PlantMaturingEventArgs>(OnPlantMaturing);
            MainPlaying.Instance.RemoveDisaster(this);
            End();
            return;
        }
    }

    private void OnPlantMaturing(PlantMaturingEventArgs args)
    {
        Plant sourcePlant = args.plant;
        if (sourcePlant == null) return;

        List<(int x, int y)> emptyAround = new List<(int x, int y)>();
        int[] dirX = { -1, 0, 1, -1, 1, -1, 0, 1 };
        int[] dirY = { -1, -1, -1, 0, 0, 1, 1, 1 };

        for (int d = 0; d < 8; d++)
        {
            int nx = sourcePlant.x + dirX[d];
            int ny = sourcePlant.y + dirY[d];
            if (nx < 0 || nx >= MainPlaying.Instance.size || ny < 0 || ny >= MainPlaying.Instance.size)
                continue;
            if (MainPlaying.Instance.plants[ny][nx] == null)
            {
                emptyAround.Add((nx, ny));
            }
        }

        if (emptyAround.Count == 0)
            return;

        var pos = emptyAround[Random.Range(0, emptyAround.Count)];
     
        Plant spore = PlantFactory.Instance.GetPlant(PlantType.SporeMushroom);
        MainPlaying.Instance.PlantAt(spore, pos.x, pos.y);
    }

    public override void End()
    {
        base.End();
    }
}
