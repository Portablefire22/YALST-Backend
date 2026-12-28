using System.Net;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using SkiaSharp;
using YalstBack.Data.Dtos;
using YalstBack.Data.LeagueModels;
using YalstBack.Services;
using YalstBack.Services.Actions;

namespace YalstBack.Controllers;


#if DEBUG
[EnableCors("_localhostOrigin")]
#else
[EnableCors("_kittenOrigin")]
#endif
[ApiController]
[Route("[controller]")]
public class SummonerController : Controller
{
    private static readonly HttpClient HttpClient = new();

    private RiotClient _riotClient;

    public SummonerController(RiotClient riotClient)
    {
        _riotClient = riotClient;
    }

    [HttpGet()]
    public async Task<ActionResult<SummonerDto>> GetSummoner([FromQuery] string? gameName, [FromQuery] string? tagLine, [FromQuery] string? region, [FromQuery] string? puuid)
    {
        SummonerModel? summoner;
        if (puuid != null)
        {
            summoner = await _riotClient.SummonerModelByPuuid(puuid,  region);
            if (summoner == null) return NotFound();
            return Ok(summoner.ToDto());
        }
        if (gameName == null ||  tagLine == null || region == null ) return BadRequest();
        summoner = await _riotClient.SummonerModelByRiotId(gameName, tagLine, region);
        if (summoner == null) return NotFound();
        return Ok(summoner.ToDto());
    }

    [HttpGet("{puuid}/rank")]
    public async Task<ActionResult<Dictionary<string, RankedModel[]>>> GetSummonerRankedHistory(string puuid)
    {
        var summoner = await _riotClient.SummonerModelByPuuid(puuid);
        if (summoner == null) return NotFound();
        var history = await _riotClient.GetRankedHistory(summoner);
        return Ok(history);
    }

    [HttpPatch("{puuid}")]
    public IActionResult UpdateSummoner(string puuid)
    {
        _riotClient.QueueAction(new QueueUpdateSummoner(puuid, null));
        return Ok();
    }

    [HttpGet("{puuid}/is-updating")]
    public ActionResult<bool> GetSummonerStatus(string puuid)
    {
        return _riotClient.InQueue(puuid);
    }

    [HttpGet("image")]
    public async Task<IActionResult> GetProfileImage([FromQuery] string? gameName, [FromQuery] string? tagLine, [FromQuery] string? region, [FromQuery] string? puuid)
    {
        SummonerModel? summoner;
        if (puuid != null)
        {
            summoner = await _riotClient.SummonerModelByPuuid(puuid,  region);
            if (summoner == null) return NotFound();
            return Ok(summoner.ToDto());
        }
        if (gameName == null ||  tagLine == null || region == null ) return BadRequest();
        summoner = await _riotClient.SummonerModelByRiotId(gameName, tagLine, region);
        if (summoner == null) return NotFound();

        var url = $"https://cdn.communitydragon.org/latest/profile-icon/{summoner.ProfileIconId}";
        var stream = await HttpClient.GetStreamAsync(url);

        using var pfp = SKImage.FromEncodedData(stream);

        var pfpSize = 350;
        var pfpPosition = new SKPoint(25, 25);
        var pfpRect = new SKRect(0, 0, pfpSize, pfpSize)
        {
            Location =  pfpPosition,
        };
        
        using var builder = new SKPathBuilder();
        builder.AddCircle(pfpPosition.X + (pfpSize / 2), pfpPosition.Y + (pfpSize / 2), 240);
        var path = builder.Snapshot();
        
        var bitmap = new SKBitmap(1200, 400);
        var canvas = new SKCanvas(bitmap);
        var backgroundColour = new SKColor(52,58,64);
        canvas.Clear(backgroundColour);
        
        using var pain = new SKPaint()
        {
            Color = SKColors.White,
            IsAntialias = true,
        };
        
        using var grayedPaint = new SKPaint()
        {
            Color = SKColors.Gray,
            IsAntialias = true,
        };



        canvas.Save();
        canvas.ClipPath(path, antialias: true);
        canvas.DrawImage(pfp, pfpRect, new SKSamplingOptions(SKFilterMode.Linear));
        canvas.Restore();
       
        
        
        var point = new SKPoint(pfpSize + 50, 100);

        var fontSize = 80;
        var font = new SKFont()
        {
            Size = fontSize
        };

        var name = summoner.GameName;
        var dist = font.MeasureText($"{name}#{summoner.TagLine}");
        while (dist + point.X > 1100)
        {
            font.Size -= 1;
            dist = font.MeasureText($"{name}#{summoner.TagLine}");
        }
        
        canvas.DrawText(name, point, font, pain);
        var x = font.MeasureText(name);
        canvas.DrawText($"#{summoner.TagLine}", point with {X = point.X + x}, font, grayedPaint);


        font.Size = 60;
        RankDto? rankModel = null;
        var history = await _riotClient.GetRankedHistory(summoner);
        history.TryGetValue("RANKED_SOLO_5x5", out var solo);
        history.TryGetValue("RANKED_FLEX_SR", out var flex);

        RankDto? s = null;
        RankDto? f = null;

        if (solo?.Length > 0) s = solo[0];
        if (flex?.Length > 0) f = flex[0];
        
        rankModel = RankDto.HighestRank(s, f);
        
        
        var rankedString = "";
        if (rankModel == null)
        {
            rankedString = "Unranked";
        }
        else
        {
            rankedString = rankModel.AsString();
        }
        
        canvas.DrawText(rankedString, point with {Y = point.Y + 90}, font, pain);

        if (rankModel != null)
        {
            var winLoss = $"{rankModel.Wins}W {rankModel.Losses}L";
            var distance = font.MeasureText(winLoss);
            canvas.DrawText(winLoss, point with {Y = point.Y + 150}, font, pain);
            var ratio = rankModel.Wins / ((float)rankModel.Wins + rankModel.Losses);
            var green = ratio >= 0.5f;

            using var pen = new SKPaint()
            {
                IsAntialias = true,
                Color = green ? SKColors.Green : SKColors.Red,
            };
            canvas.DrawText($"({ratio:P})", point with {Y = point.Y + 150, X = point.X + distance + 30}, font, pen);
        }
        
        
        var webp = bitmap.Encode(SKEncodedImageFormat.Webp, 100);
        return File(webp.AsStream(), "image/webp");
    }
    
}