```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.34GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |------------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     |   243.57 ns |   0.094 ns |  0.062 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     |   770.72 ns |  15.697 ns | 10.382 ns |  3.16 |    0.04 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     |   752.95 ns |  10.066 ns |  6.658 ns |  3.09 |    0.03 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 1,014.66 ns |  19.778 ns | 13.082 ns |  4.17 |    0.05 |    4 | 0.0114 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |    57.46 ns |   0.557 ns |  0.332 ns |  0.24 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |             |            |           |       |         |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           |   243.51 ns |   0.876 ns |  0.048 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           |   801.86 ns |  73.495 ns |  4.029 ns |  3.29 |    0.01 |    3 | 0.0019 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           |   783.41 ns | 215.942 ns | 11.837 ns |  3.22 |    0.04 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           |   966.98 ns |  88.221 ns |  4.836 ns |  3.97 |    0.02 |    4 | 0.0114 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |    58.83 ns |  11.707 ns |  0.642 ns |  0.24 |    0.00 |    1 |      - |         - |          NA |
