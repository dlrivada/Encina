```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.6 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 243.74 ns |  0.169 ns | 0.112 ns |  1.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 414.37 ns |  2.388 ns | 1.579 ns |  1.70 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 422.18 ns |  1.322 ns | 0.786 ns |  1.73 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 518.51 ns |  2.426 ns | 1.605 ns |  2.13 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |  48.68 ns |  0.050 ns | 0.030 ns |  0.20 |    1 |      - |         - |          NA |
|                    |            |                |             |           |           |          |       |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           | 243.77 ns |  0.164 ns | 0.009 ns |  1.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           | 419.02 ns | 43.567 ns | 2.388 ns |  1.72 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           | 420.87 ns |  2.309 ns | 0.127 ns |  1.73 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 547.51 ns | 27.924 ns | 1.531 ns |  2.25 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |  48.25 ns |  0.138 ns | 0.008 ns |  0.20 |    1 |      - |         - |          NA |
