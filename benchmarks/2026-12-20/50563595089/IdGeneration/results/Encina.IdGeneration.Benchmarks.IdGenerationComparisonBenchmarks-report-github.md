```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.91GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.54 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method             | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------ |----------:|---------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 3           | 243.60 ns | 0.145 ns | 0.096 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 3           | 598.46 ns | 3.697 ns | 2.445 ns |  2.46 |    0.01 |    3 |      - |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 3           | 602.25 ns | 2.202 ns | 1.310 ns |  2.47 |    0.01 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 3           | 764.92 ns | 3.466 ns | 2.063 ns |  3.14 |    0.01 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     | 3           |  61.34 ns | 0.666 ns | 0.440 ns |  0.25 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |             |           |          |          |       |         |      |        |           |             |
| Snowflake          | MediumRun  | 15             | 2           | 10          | 243.62 ns | 0.052 ns | 0.076 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | MediumRun  | 15             | 2           | 10          | 598.00 ns | 3.210 ns | 4.501 ns |  2.45 |    0.02 |    3 |      - |      40 B |          NA |
| UuidV7             | MediumRun  | 15             | 2           | 10          | 601.66 ns | 2.015 ns | 2.889 ns |  2.47 |    0.01 |    3 |      - |         - |          NA |
| ShardPrefixed      | MediumRun  | 15             | 2           | 10          | 778.28 ns | 4.196 ns | 5.455 ns |  3.19 |    0.02 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | MediumRun  | 15             | 2           | 10          |  60.61 ns | 0.209 ns | 0.279 ns |  0.25 |    0.00 |    1 |      - |         - |          NA |
