```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method             | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------ |----------:|---------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 3           | 243.76 ns | 0.139 ns | 0.092 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 3           | 377.68 ns | 1.224 ns | 0.810 ns |  1.55 |    0.00 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 3           | 385.90 ns | 0.989 ns | 0.654 ns |  1.58 |    0.00 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 3           | 474.15 ns | 0.828 ns | 0.493 ns |  1.95 |    0.00 |    4 | 0.0024 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     | 3           |  45.20 ns | 0.070 ns | 0.041 ns |  0.19 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |             |           |          |          |       |         |      |        |           |             |
| Snowflake          | MediumRun  | 15             | 2           | 10          | 243.79 ns | 0.056 ns | 0.083 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | MediumRun  | 15             | 2           | 10          | 380.27 ns | 0.796 ns | 1.191 ns |  1.56 |    0.00 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | MediumRun  | 15             | 2           | 10          | 389.94 ns | 3.737 ns | 5.360 ns |  1.60 |    0.02 |    3 |      - |         - |          NA |
| ShardPrefixed      | MediumRun  | 15             | 2           | 10          | 490.72 ns | 0.952 ns | 1.366 ns |  2.01 |    0.01 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | MediumRun  | 15             | 2           | 10          |  45.27 ns | 0.245 ns | 0.343 ns |  0.19 |    0.00 |    1 |      - |         - |          NA |
