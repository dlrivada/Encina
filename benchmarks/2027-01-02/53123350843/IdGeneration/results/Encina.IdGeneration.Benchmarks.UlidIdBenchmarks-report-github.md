```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 658.7 ns |  4.22 ns | 2.79 ns |  1.08 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 603.5 ns |  2.69 ns | 1.78 ns |  0.99 |      - |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 609.2 ns |  4.64 ns | 3.07 ns |  1.00 |      - |      40 B |        1.00 |
|                   |            |                |             |          |          |         |       |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 663.9 ns | 49.83 ns | 2.73 ns |  1.09 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 602.7 ns | 31.00 ns | 1.70 ns |  0.99 |      - |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 608.5 ns | 53.41 ns | 2.93 ns |  1.00 |      - |      40 B |        1.00 |
