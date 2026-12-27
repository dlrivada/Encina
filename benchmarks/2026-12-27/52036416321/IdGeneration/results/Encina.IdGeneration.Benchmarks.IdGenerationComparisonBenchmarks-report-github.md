```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method             | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 3           | 243.58 ns |  0.049 ns |  0.033 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 3           | 682.14 ns |  4.644 ns |  3.072 ns |  2.80 |    0.01 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 3           | 663.91 ns |  4.883 ns |  3.230 ns |  2.73 |    0.01 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 3           | 878.12 ns | 12.176 ns |  8.054 ns |  3.61 |    0.03 |    4 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     | 3           |  51.41 ns |  0.178 ns |  0.118 ns |  0.21 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |             |           |           |           |       |         |      |        |           |             |
| Snowflake          | MediumRun  | 15             | 2           | 10          | 243.61 ns |  0.023 ns |  0.034 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | MediumRun  | 15             | 2           | 10          | 691.28 ns | 11.649 ns | 17.436 ns |  2.84 |    0.07 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | MediumRun  | 15             | 2           | 10          | 683.82 ns | 13.947 ns | 20.875 ns |  2.81 |    0.08 |    3 |      - |         - |          NA |
| ShardPrefixed      | MediumRun  | 15             | 2           | 10          | 892.86 ns |  7.866 ns | 11.530 ns |  3.67 |    0.05 |    4 | 0.0124 |     216 B |          NA |
| DotNet_GuidNewGuid | MediumRun  | 15             | 2           | 10          |  51.59 ns |  0.056 ns |  0.082 ns |  0.21 |    0.00 |    1 |      - |         - |          NA |
