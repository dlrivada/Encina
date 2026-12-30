```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 243.63 ns |   0.023 ns |  0.015 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 688.32 ns |  14.976 ns |  8.912 ns |  2.83 |    0.03 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 669.67 ns |   8.070 ns |  5.338 ns |  2.75 |    0.02 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 884.57 ns |  14.983 ns |  8.916 ns |  3.63 |    0.03 |    4 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |  51.58 ns |   0.130 ns |  0.077 ns |  0.21 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |           |            |           |       |         |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           | 243.58 ns |   0.956 ns |  0.052 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           | 683.91 ns | 333.534 ns | 18.282 ns |  2.81 |    0.07 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           | 689.94 ns |  52.879 ns |  2.898 ns |  2.83 |    0.01 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 883.65 ns | 356.259 ns | 19.528 ns |  3.63 |    0.07 |    4 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |  51.50 ns |   1.310 ns |  0.072 ns |  0.21 |    0.00 |    1 |      - |         - |          NA |
