```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 243.61 ns |   0.143 ns |  0.095 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 404.91 ns |  24.707 ns | 16.342 ns |  1.66 |    0.06 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 402.83 ns |  16.468 ns |  9.800 ns |  1.65 |    0.04 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 501.84 ns |   3.104 ns |  1.623 ns |  2.06 |    0.01 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |  48.85 ns |   2.192 ns |  1.450 ns |  0.20 |    0.01 |    1 |      - |         - |          NA |
|                    |            |                |             |           |            |           |       |         |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           | 243.97 ns |  10.291 ns |  0.564 ns |  1.00 |    0.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           | 427.12 ns | 503.023 ns | 27.572 ns |  1.75 |    0.10 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           | 415.67 ns | 403.457 ns | 22.115 ns |  1.70 |    0.08 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 542.43 ns | 195.587 ns | 10.721 ns |  2.22 |    0.04 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |  49.58 ns |  34.238 ns |  1.877 ns |  0.20 |    0.01 |    1 |      - |         - |          NA |
