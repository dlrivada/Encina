```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 243.63 ns |   0.042 ns |  0.028 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 678.06 ns |   6.845 ns |  4.527 ns |  2.78 |    0.02 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 658.45 ns |   4.460 ns |  2.950 ns |  2.70 |    0.01 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 842.52 ns |  16.344 ns | 10.810 ns |  3.46 |    0.04 |    4 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |  51.39 ns |   0.116 ns |  0.069 ns |  0.21 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |           |            |           |       |         |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           | 243.62 ns |   0.863 ns |  0.047 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           | 658.18 ns |  49.432 ns |  2.710 ns |  2.70 |    0.01 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           | 649.44 ns |  41.290 ns |  2.263 ns |  2.67 |    0.01 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 854.22 ns | 252.142 ns | 13.821 ns |  3.51 |    0.05 |    4 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |  51.93 ns |   2.406 ns |  0.132 ns |  0.21 |    0.00 |    1 |      - |         - |          NA |
