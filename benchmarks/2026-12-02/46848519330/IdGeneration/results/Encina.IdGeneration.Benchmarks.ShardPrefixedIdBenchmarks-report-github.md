```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                         | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| Generate_TimestampRandomFormat | Job-YFEFPZ | 10             | Default     | 847.5 ns |   4.48 ns | 2.96 ns |  1.05 | 0.0057 |     151 B |        1.26 |
| Generate_ToString              | Job-YFEFPZ | 10             | Default     | 884.2 ns |   3.60 ns | 1.88 ns |  1.10 | 0.0086 |     216 B |        1.80 |
| Generate_UlidFormat            | Job-YFEFPZ | 10             | Default     | 807.3 ns |   4.04 ns | 2.67 ns |  1.00 | 0.0048 |     120 B |        1.00 |
| Generate_UuidV7Format          | Job-YFEFPZ | 10             | Default     | 749.1 ns |   5.37 ns | 3.55 ns |  0.93 | 0.0038 |      96 B |        0.80 |
| ExtractShardId_Ulid            | Job-YFEFPZ | 10             | Default     | 760.7 ns |   3.84 ns | 2.54 ns |  0.94 | 0.0048 |     120 B |        1.00 |
|                                |            |                |             |          |           |         |       |        |           |             |
| Generate_TimestampRandomFormat | ShortRun   | 3              | 1           | 861.1 ns | 110.00 ns | 6.03 ns |  1.14 | 0.0057 |     151 B |        1.26 |
| Generate_ToString              | ShortRun   | 3              | 1           | 840.9 ns |  78.52 ns | 4.30 ns |  1.11 | 0.0086 |     216 B |        1.80 |
| Generate_UlidFormat            | ShortRun   | 3              | 1           | 758.3 ns | 102.99 ns | 5.65 ns |  1.00 | 0.0048 |     120 B |        1.00 |
| Generate_UuidV7Format          | ShortRun   | 3              | 1           | 662.8 ns |  54.16 ns | 2.97 ns |  0.87 | 0.0038 |      96 B |        0.80 |
| ExtractShardId_Ulid            | ShortRun   | 3              | 1           | 721.2 ns |  87.48 ns | 4.80 ns |  0.95 | 0.0048 |     120 B |        1.00 |
