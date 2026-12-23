```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 243.65 ns |  0.188 ns | 0.124 ns |  1.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 420.58 ns |  1.423 ns | 0.847 ns |  1.73 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 426.50 ns |  1.398 ns | 0.925 ns |  1.75 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 538.45 ns |  1.609 ns | 0.957 ns |  2.21 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |  48.52 ns |  0.079 ns | 0.047 ns |  0.20 |    1 |      - |         - |          NA |
|                    |            |                |             |           |           |          |       |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           | 243.59 ns |  2.242 ns | 0.123 ns |  1.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           | 420.51 ns | 23.628 ns | 1.295 ns |  1.73 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           | 426.68 ns | 16.389 ns | 0.898 ns |  1.75 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 559.68 ns | 12.345 ns | 0.677 ns |  2.30 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |  48.58 ns |  0.808 ns | 0.044 ns |  0.20 |    1 |      - |         - |          NA |
