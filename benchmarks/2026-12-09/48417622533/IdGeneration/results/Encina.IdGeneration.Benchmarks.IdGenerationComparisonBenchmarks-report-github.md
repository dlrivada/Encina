```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.69 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 243.71 ns |   0.051 ns |  0.034 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 551.11 ns |  18.609 ns | 12.309 ns |  2.26 |    0.05 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 538.26 ns |  16.890 ns | 11.171 ns |  2.21 |    0.04 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 724.41 ns |  24.003 ns | 15.876 ns |  2.97 |    0.06 |    4 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |  63.56 ns |   1.855 ns |  1.227 ns |  0.26 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |           |            |           |       |         |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           | 243.70 ns |   0.586 ns |  0.032 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           | 581.37 ns | 428.336 ns | 23.479 ns |  2.39 |    0.08 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           | 525.13 ns |  53.519 ns |  2.934 ns |  2.15 |    0.01 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 686.42 ns | 144.714 ns |  7.932 ns |  2.82 |    0.03 |    3 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |  62.83 ns |   4.788 ns |  0.262 ns |  0.26 |    0.00 |    1 |      - |         - |          NA |
