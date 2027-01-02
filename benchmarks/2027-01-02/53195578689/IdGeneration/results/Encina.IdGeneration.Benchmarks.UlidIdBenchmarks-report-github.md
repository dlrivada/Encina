```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error       | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|------------:|---------:|------:|--------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 664.5 ns |     4.69 ns |  2.79 ns |  1.07 |    0.01 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 609.4 ns |     4.28 ns |  2.83 ns |  0.98 |    0.01 |      - |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 621.0 ns |     8.35 ns |  5.52 ns |  1.00 |    0.00 |      - |      40 B |        1.00 |
|                   |            |                |             |          |             |          |       |         |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 668.0 ns |    10.17 ns |  0.56 ns |  1.09 |    0.01 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 641.2 ns | 1,098.17 ns | 60.19 ns |  1.04 |    0.08 |      - |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 614.9 ns |    60.82 ns |  3.33 ns |  1.00 |    0.00 |      - |      40 B |        1.00 |
