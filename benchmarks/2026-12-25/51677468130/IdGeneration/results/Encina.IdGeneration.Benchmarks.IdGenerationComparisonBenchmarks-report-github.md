```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method             | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 3           | 243.63 ns |  0.024 ns |  0.016 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 3           | 714.75 ns |  8.725 ns |  5.771 ns |  2.93 |    0.02 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 3           | 668.30 ns |  3.662 ns |  1.915 ns |  2.74 |    0.01 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 3           | 891.33 ns | 12.806 ns |  7.620 ns |  3.66 |    0.03 |    4 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     | 3           |  51.17 ns |  0.202 ns |  0.120 ns |  0.21 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |             |           |           |           |       |         |      |        |           |             |
| Snowflake          | MediumRun  | 15             | 2           | 10          | 243.63 ns |  0.022 ns |  0.033 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | MediumRun  | 15             | 2           | 10          | 705.87 ns |  9.748 ns | 14.289 ns |  2.90 |    0.06 |    4 | 0.0019 |      40 B |          NA |
| UuidV7             | MediumRun  | 15             | 2           | 10          | 672.97 ns |  2.901 ns |  4.066 ns |  2.76 |    0.02 |    3 |      - |         - |          NA |
| ShardPrefixed      | MediumRun  | 15             | 2           | 10          | 900.36 ns | 12.814 ns | 18.782 ns |  3.70 |    0.08 |    5 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | MediumRun  | 15             | 2           | 10          |  52.18 ns |  0.435 ns |  0.638 ns |  0.21 |    0.00 |    1 |      - |         - |          NA |
