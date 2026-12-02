```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.1 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     |   243.62 ns |   0.243 ns |  0.144 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     |   864.64 ns |   6.176 ns |  4.085 ns |  3.55 |    0.02 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     |   840.29 ns |   9.429 ns |  6.236 ns |  3.45 |    0.02 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 1,076.16 ns |  12.381 ns |  6.476 ns |  4.42 |    0.03 |    4 | 0.0114 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |    66.29 ns |   0.112 ns |  0.059 ns |  0.27 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |             |            |           |       |         |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           |   243.61 ns |   2.223 ns |  0.122 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           |   862.65 ns |  48.330 ns |  2.649 ns |  3.54 |    0.01 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           |   891.00 ns | 117.701 ns |  6.452 ns |  3.66 |    0.02 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 1,107.14 ns | 215.065 ns | 11.788 ns |  4.54 |    0.04 |    4 | 0.0114 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |    66.27 ns |   0.647 ns |  0.035 ns |  0.27 |    0.00 |    1 |      - |         - |          NA |
