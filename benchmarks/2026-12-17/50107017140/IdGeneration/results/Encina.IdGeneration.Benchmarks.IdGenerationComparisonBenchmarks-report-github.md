```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.69 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method             | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|-----:|-------:|----------:|------------:|
| Snowflake          | Job-YFEFPZ | 10             | Default     | 243.58 ns |  0.151 ns | 0.090 ns |  1.00 |    2 |      - |         - |          NA |
| Ulid               | Job-YFEFPZ | 10             | Default     | 426.90 ns |  1.922 ns | 1.271 ns |  1.75 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | Job-YFEFPZ | 10             | Default     | 428.24 ns |  2.135 ns | 1.412 ns |  1.76 |    3 |      - |         - |          NA |
| ShardPrefixed      | Job-YFEFPZ | 10             | Default     | 530.77 ns |  2.454 ns | 1.623 ns |  2.18 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | Job-YFEFPZ | 10             | Default     |  49.46 ns |  0.161 ns | 0.096 ns |  0.20 |    1 |      - |         - |          NA |
|                    |            |                |             |           |           |          |       |      |        |           |             |
| Snowflake          | ShortRun   | 3              | 1           | 244.17 ns | 15.741 ns | 0.863 ns |  1.00 |    2 |      - |         - |          NA |
| Ulid               | ShortRun   | 3              | 1           | 420.52 ns |  5.114 ns | 0.280 ns |  1.72 |    3 | 0.0005 |      40 B |          NA |
| UuidV7             | ShortRun   | 3              | 1           | 427.97 ns |  3.315 ns | 0.182 ns |  1.75 |    3 |      - |         - |          NA |
| ShardPrefixed      | ShortRun   | 3              | 1           | 548.59 ns | 11.433 ns | 0.627 ns |  2.25 |    4 | 0.0019 |     216 B |          NA |
| DotNet_GuidNewGuid | ShortRun   | 3              | 1           |  49.66 ns |  1.776 ns | 0.097 ns |  0.20 |    1 |      - |         - |          NA |
