```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 730.4 ns |  4.11 ns | 2.44 ns |  1.25 | 0.0048 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 581.3 ns |  4.32 ns | 2.26 ns |  0.99 | 0.0010 |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 585.7 ns |  3.06 ns | 2.02 ns |  1.00 | 0.0010 |      40 B |        1.00 |
|                   |            |                |             |          |          |         |       |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 726.9 ns | 73.00 ns | 4.00 ns |  1.24 | 0.0048 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 578.8 ns | 40.64 ns | 2.23 ns |  0.98 | 0.0010 |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 588.1 ns | 43.26 ns | 2.37 ns |  1.00 | 0.0010 |      40 B |        1.00 |
