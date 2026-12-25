```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     |   243.53 ns |   0.086 ns |  0.057 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     |   801.48 ns |   1.293 ns |  0.855 ns |  3.29 |    0.00 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     |   830.81 ns |   2.096 ns |  1.386 ns |  3.41 |    0.01 |    4 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 1,017.90 ns |   9.264 ns |  4.845 ns |  4.18 |    0.02 |    5 | 0.0114 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |    68.46 ns |   0.127 ns |  0.066 ns |  0.28 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |             |            |           |       |         |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           |   243.65 ns |   2.145 ns |  0.118 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           |   816.46 ns | 237.419 ns | 13.014 ns |  3.35 |    0.05 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           |   835.40 ns | 137.109 ns |  7.515 ns |  3.43 |    0.03 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 1,011.03 ns |  87.227 ns |  4.781 ns |  4.15 |    0.02 |    4 | 0.0114 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |    67.41 ns |   0.680 ns |  0.037 ns |  0.28 |    0.00 |    1 |      - |         - |          NA |
