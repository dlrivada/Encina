```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.05 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 243.61 ns |   0.116 ns | 0.069 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 599.10 ns |   6.876 ns | 4.548 ns |  2.46 |    0.02 |    3 |      - |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 603.40 ns |   2.609 ns | 1.726 ns |  2.48 |    0.01 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 748.24 ns |   4.632 ns | 2.756 ns |  3.07 |    0.01 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |  61.82 ns |   0.149 ns | 0.089 ns |  0.25 |    0.00 |    1 |      - |         - |          NA |
|                    |            |                |             |           |            |          |       |         |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           | 243.64 ns |   1.290 ns | 0.071 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           | 603.61 ns | 149.643 ns | 8.202 ns |  2.48 |    0.03 |    3 |      - |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           | 607.18 ns |  25.187 ns | 1.381 ns |  2.49 |    0.00 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 788.59 ns |  35.274 ns | 1.934 ns |  3.24 |    0.01 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |  62.12 ns |   4.278 ns | 0.235 ns |  0.25 |    0.00 |    1 |      - |         - |          NA |
