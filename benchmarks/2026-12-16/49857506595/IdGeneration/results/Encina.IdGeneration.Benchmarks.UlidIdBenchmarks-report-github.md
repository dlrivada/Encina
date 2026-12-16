```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.92 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 703.8 ns |  4.97 ns | 2.96 ns |  1.19 | 0.0048 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 579.0 ns |  4.23 ns | 2.80 ns |  0.98 | 0.0010 |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 593.0 ns |  2.20 ns | 1.46 ns |  1.00 | 0.0010 |      40 B |        1.00 |
|                   |            |                |             |          |          |         |       |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 735.3 ns | 14.53 ns | 0.80 ns |  1.24 | 0.0048 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 637.6 ns | 20.64 ns | 1.13 ns |  1.08 | 0.0010 |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 591.5 ns | 43.80 ns | 2.40 ns |  1.00 | 0.0010 |      40 B |        1.00 |
