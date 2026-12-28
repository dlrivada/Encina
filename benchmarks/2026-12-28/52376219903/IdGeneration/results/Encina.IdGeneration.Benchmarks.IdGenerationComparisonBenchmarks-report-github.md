```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 243.61 ns |  0.178 ns | 0.118 ns |  1.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 423.31 ns |  2.016 ns | 1.334 ns |  1.74 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 427.31 ns |  1.734 ns | 1.147 ns |  1.75 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 529.88 ns |  2.301 ns | 1.522 ns |  2.18 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |  48.27 ns |  0.085 ns | 0.051 ns |  0.20 |    1 |      - |         - |          NA |
|                    |            |                |             |           |           |          |       |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           | 244.08 ns | 16.758 ns | 0.919 ns |  1.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           | 417.76 ns |  7.957 ns | 0.436 ns |  1.71 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           | 424.42 ns | 12.978 ns | 0.711 ns |  1.74 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 566.30 ns | 25.938 ns | 1.422 ns |  2.32 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |  48.55 ns |  0.641 ns | 0.035 ns |  0.20 |    1 |      - |         - |          NA |
