```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.14 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method             | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error     | StdDev    | Median      | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------ |------------:|----------:|----------:|------------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 3           |   243.58 ns |  0.172 ns |  0.102 ns |   243.53 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 3           |   811.47 ns |  5.875 ns |  3.886 ns |   811.49 ns |  3.33 |    0.02 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 3           |   789.46 ns |  8.252 ns |  5.458 ns |   789.62 ns |  3.24 |    0.02 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 3           | 1,052.99 ns |  4.963 ns |  3.283 ns | 1,052.56 ns |  4.32 |    0.01 |    4 | 0.0114 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     | 3           |    68.58 ns |  0.307 ns |  0.203 ns |    68.48 ns |  0.28 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |             |             |           |           |             |       |         |      |        |           |             |
| Snowflake          | MediumRun  | 15             | 2           | 10          |   243.51 ns |  0.020 ns |  0.028 ns |   243.52 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | MediumRun  | 15             | 2           | 10          |   810.53 ns |  2.852 ns |  4.268 ns |   810.52 ns |  3.33 |    0.02 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | MediumRun  | 15             | 2           | 10          |   806.91 ns | 15.213 ns | 22.299 ns |   790.11 ns |  3.31 |    0.09 |    3 |      - |         - |          NA |
| ShardPrefixed      | MediumRun  | 15             | 2           | 10          | 1,053.08 ns |  6.868 ns |  9.401 ns | 1,054.03 ns |  4.32 |    0.04 |    4 | 0.0114 |     216 B |          NA |
| DotNet_GuidNewGuid | MediumRun  | 15             | 2           | 10          |    68.50 ns |  0.781 ns |  1.069 ns |    68.60 ns |  0.28 |    0.00 |    1 |      - |         - |          NA |
