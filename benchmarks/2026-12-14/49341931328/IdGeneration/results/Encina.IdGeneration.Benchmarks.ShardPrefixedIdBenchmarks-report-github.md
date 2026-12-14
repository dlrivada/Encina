```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                         | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Generate_TimestampRandomFormat | Job-YFEFPZ | 10             | Default     | 491.0 ns |   9.54 ns |  4.99 ns |  1.07 |    0.03 | 0.0010 |     151 B |        1.26 |
| Generate_ToString              | Job-YFEFPZ | 10             | Default     | 488.5 ns |   3.49 ns |  1.83 ns |  1.07 |    0.03 | 0.0019 |     216 B |        1.80 |
| Generate_UlidFormat            | Job-YFEFPZ | 10             | Default     | 458.2 ns |  18.99 ns | 12.56 ns |  1.00 |    0.00 | 0.0014 |     120 B |        1.00 |
| Generate_UuidV7Format          | Job-YFEFPZ | 10             | Default     | 441.1 ns |  25.38 ns | 16.79 ns |  0.96 |    0.04 | 0.0010 |      96 B |        0.80 |
| ExtractShardId_Ulid            | Job-YFEFPZ | 10             | Default     | 461.4 ns |  15.84 ns |  8.28 ns |  1.01 |    0.03 | 0.0014 |     120 B |        1.00 |
|                                |            |                |             |          |           |          |       |         |        |           |             |
| Generate_TimestampRandomFormat | ShortRun   | 3              | 1           | 502.4 ns | 397.39 ns | 21.78 ns |  1.12 |    0.05 | 0.0010 |     151 B |        1.26 |
| Generate_ToString              | ShortRun   | 3              | 1           | 515.4 ns | 781.31 ns | 42.83 ns |  1.15 |    0.09 | 0.0019 |     216 B |        1.80 |
| Generate_UlidFormat            | ShortRun   | 3              | 1           | 448.7 ns | 180.93 ns |  9.92 ns |  1.00 |    0.00 | 0.0014 |     120 B |        1.00 |
| Generate_UuidV7Format          | ShortRun   | 3              | 1           | 431.4 ns | 262.63 ns | 14.40 ns |  0.96 |    0.03 | 0.0010 |      96 B |        0.80 |
| ExtractShardId_Ulid            | ShortRun   | 3              | 1           | 470.2 ns | 411.36 ns | 22.55 ns |  1.05 |    0.05 | 0.0014 |     120 B |        1.00 |
