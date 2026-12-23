```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                         | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |---------:|----------:|--------:|------:|--------:|-------:|----------:|------------:|
| Generate_TimestampRandomFormat | Job-YFEFPZ | 10             | Default     | 738.8 ns |   8.69 ns | 5.17 ns |  1.08 |    0.02 | 0.0010 |     151 B |        1.26 |
| Generate_ToString              | Job-YFEFPZ | 10             | Default     | 771.6 ns |   3.99 ns | 2.64 ns |  1.13 |    0.01 | 0.0019 |     216 B |        1.80 |
| Generate_UlidFormat            | Job-YFEFPZ | 10             | Default     | 681.7 ns |  13.79 ns | 9.12 ns |  1.00 |    0.00 | 0.0010 |     120 B |        1.00 |
| Generate_UuidV7Format          | Job-YFEFPZ | 10             | Default     | 652.9 ns |   8.63 ns | 5.71 ns |  0.96 |    0.01 | 0.0010 |      96 B |        0.80 |
| ExtractShardId_Ulid            | Job-YFEFPZ | 10             | Default     | 688.5 ns |   2.13 ns | 1.41 ns |  1.01 |    0.01 | 0.0010 |     120 B |        1.00 |
|                                |            |                |             |          |           |         |       |         |        |           |             |
| Generate_TimestampRandomFormat | ShortRun   | 3              | 1           | 758.5 ns |  42.67 ns | 2.34 ns |  1.11 |    0.01 | 0.0010 |     151 B |        1.26 |
| Generate_ToString              | ShortRun   | 3              | 1           | 740.6 ns | 117.37 ns | 6.43 ns |  1.08 |    0.01 | 0.0019 |     216 B |        1.80 |
| Generate_UlidFormat            | ShortRun   | 3              | 1           | 684.5 ns |  99.21 ns | 5.44 ns |  1.00 |    0.00 | 0.0010 |     120 B |        1.00 |
| Generate_UuidV7Format          | ShortRun   | 3              | 1           | 648.2 ns |  41.32 ns | 2.26 ns |  0.95 |    0.01 | 0.0010 |      96 B |        0.80 |
| ExtractShardId_Ulid            | ShortRun   | 3              | 1           | 702.2 ns |  15.52 ns | 0.85 ns |  1.03 |    0.01 | 0.0010 |     120 B |        1.00 |
