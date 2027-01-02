```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 243.72 ns |   0.028 ns |  0.018 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 526.98 ns |  13.029 ns |  8.618 ns |  2.16 |    0.03 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 517.75 ns |   8.656 ns |  5.725 ns |  2.12 |    0.02 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 675.16 ns |  10.397 ns |  6.187 ns |  2.77 |    0.02 |    4 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |  62.83 ns |   0.233 ns |  0.122 ns |  0.26 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |           |            |           |       |         |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           | 243.73 ns |   0.364 ns |  0.020 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           | 551.63 ns | 417.203 ns | 22.868 ns |  2.26 |    0.08 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           | 503.14 ns | 182.659 ns | 10.012 ns |  2.06 |    0.04 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 685.31 ns | 476.127 ns | 26.098 ns |  2.81 |    0.09 |    4 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |  62.87 ns |  16.416 ns |  0.900 ns |  0.26 |    0.00 |    1 |      - |         - |          NA |
