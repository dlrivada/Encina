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
| Method                         | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |---------:|---------:|--------:|------:|--------:|-------:|----------:|------------:|
| Generate_TimestampRandomFormat | Job-YFEFPZ | 10             | Default     | 545.6 ns | 13.71 ns | 9.07 ns |  1.13 |    0.02 | 0.0010 |     151 B |        1.26 |
| Generate_ToString              | Job-YFEFPZ | 10             | Default     | 545.7 ns |  7.14 ns | 4.25 ns |  1.13 |    0.01 | 0.0019 |     216 B |        1.80 |
| Generate_UlidFormat            | Job-YFEFPZ | 10             | Default     | 483.0 ns |  2.17 ns | 1.29 ns |  1.00 |    0.00 | 0.0010 |     120 B |        1.00 |
| Generate_UuidV7Format          | Job-YFEFPZ | 10             | Default     | 468.4 ns |  2.99 ns | 1.98 ns |  0.97 |    0.00 | 0.0010 |      96 B |        0.80 |
| ExtractShardId_Ulid            | Job-YFEFPZ | 10             | Default     | 488.9 ns |  1.09 ns | 0.65 ns |  1.01 |    0.00 | 0.0010 |     120 B |        1.00 |
|                                |            |                |             |          |          |         |       |         |        |           |             |
| Generate_TimestampRandomFormat | ShortRun   | 3              | 1           | 536.3 ns |  8.84 ns | 0.48 ns |  1.12 |    0.00 | 0.0010 |     151 B |        1.26 |
| Generate_ToString              | ShortRun   | 3              | 1           | 530.6 ns | 21.40 ns | 1.17 ns |  1.11 |    0.00 | 0.0019 |     216 B |        1.80 |
| Generate_UlidFormat            | ShortRun   | 3              | 1           | 479.2 ns |  9.83 ns | 0.54 ns |  1.00 |    0.00 | 0.0010 |     120 B |        1.00 |
| Generate_UuidV7Format          | ShortRun   | 3              | 1           | 463.9 ns | 40.59 ns | 2.22 ns |  0.97 |    0.00 | 0.0010 |      96 B |        0.80 |
| ExtractShardId_Ulid            | ShortRun   | 3              | 1           | 493.3 ns | 92.45 ns | 5.07 ns |  1.03 |    0.01 | 0.0010 |     120 B |        1.00 |
