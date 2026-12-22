```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 243.64 ns |  0.132 ns | 0.088 ns |  1.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 416.97 ns |  1.483 ns | 0.883 ns |  1.71 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 425.35 ns |  1.752 ns | 1.043 ns |  1.75 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 533.17 ns |  2.387 ns | 1.421 ns |  2.19 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |  48.37 ns |  0.165 ns | 0.109 ns |  0.20 |    1 |      - |         - |          NA |
|                    |            |                |             |           |           |          |       |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           | 243.69 ns |  1.497 ns | 0.082 ns |  1.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           | 419.59 ns |  6.521 ns | 0.357 ns |  1.72 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           | 428.38 ns | 15.296 ns | 0.838 ns |  1.76 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 557.60 ns |  6.164 ns | 0.338 ns |  2.29 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |  48.57 ns |  1.567 ns | 0.086 ns |  0.20 |    1 |      - |         - |          NA |
