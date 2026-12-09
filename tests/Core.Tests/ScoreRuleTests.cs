using System.Linq;
using Carom.Core;
using Carom.Shared;
using Xunit;

public class ScoreRuleTests
{
    // T, B, L, R: bi cái (trắng) chạm băng. y, r: bi cái chạm bi vàng, đỏ.
    // x: bi đỏ chạm băng. k: bi vàng chạm bi đỏ. t: bi cái tì nhẹ vào băng trên.
    [Theory]
    [InlineData("rTRBy", MissReason.None)]
    [InlineData("TRBry", MissReason.None)] // đủ 3 băng trước cả bi thứ nhất
    [InlineData("TrRyB", MissReason.NotEnoughCushions)]
    [InlineData("rTRTLy", MissReason.None)]
    [InlineData("rTTTy", MissReason.None)] // chạm lại cùng một băng vẫn tính
    [InlineData("rTRy", MissReason.NotEnoughCushions)]
    [InlineData("ry", MissReason.NotEnoughCushions)]
    [InlineData("rTRyBL", MissReason.NotEnoughCushions)] // đủ băng quá muộn
    [InlineData("rTrRrBy", MissReason.None)] // chạm lại bi thứ nhất không sao
    [InlineData("rTRBL", MissReason.SecondBallNotHit)]
    [InlineData("rTRBr", MissReason.SecondBallNotHit)]
    [InlineData("TRBL", MissReason.NoBallHit)]
    [InlineData("", MissReason.NoBallHit)]
    [InlineData("rxxxy", MissReason.NotEnoughCushions)] // băng của bi khác không tính
    [InlineData("rTRBk", MissReason.SecondBallNotHit)] // bi khác chạm nhau không tính
    [InlineData("rTttty", MissReason.NotEnoughCushions)] // tì vào băng chỉ tính một lần
    [InlineData("rtRBy", MissReason.None)] // chạm nhẹ nhưng là băng mới thì vẫn tính
    public void Tinh_diem(string hits, MissReason expected)
    {
        Assert.Equal(expected, ScoreRule.Judge(BallId.White, hits.Select(Parse).ToList()));
    }

    [Fact]
    public void Bi_cai_la_bi_vang()
    {
        // Vàng chạm trắng, 3 băng, chạm đỏ. Va chạm luôn ghi bi số nhỏ trước.
        var hits = new[] { Ball(BallId.White, BallId.Yellow), Cushion(BallId.Yellow, CushionId.Top), Cushion(BallId.Yellow, CushionId.Left),
            Cushion(BallId.Yellow, CushionId.Bottom), Ball(BallId.Yellow, BallId.Red) };

        Assert.Equal(MissReason.None, ScoreRule.Judge(BallId.Yellow, hits));
        Assert.Equal(MissReason.SecondBallNotHit, ScoreRule.Judge(BallId.White, hits));
    }

    private static ShotCollision Parse(char hit)
    {
        switch (hit)
        {
            case 'T': return Cushion(BallId.White, CushionId.Top);
            case 'B': return Cushion(BallId.White, CushionId.Bottom);
            case 'L': return Cushion(BallId.White, CushionId.Left);
            case 'R': return Cushion(BallId.White, CushionId.Right);
            case 't': return Cushion(BallId.White, CushionId.Top, 0.002);
            case 'x': return Cushion(BallId.Red, CushionId.Top);
            case 'y': return Ball(BallId.White, BallId.Yellow);
            case 'r': return Ball(BallId.White, BallId.Red);
            default: return Ball(BallId.Yellow, BallId.Red);
        }
    }

    private static ShotCollision Cushion(BallId ball, CushionId cushion, double strength = 1)
    {
        return new ShotCollision { kind = CollisionKind.Cushion, ball = ball, cushion = cushion, strength = strength };
    }

    private static ShotCollision Ball(BallId a, BallId b)
    {
        return new ShotCollision { kind = CollisionKind.Ball, ball = a, otherBall = b, strength = 1 };
    }
}
