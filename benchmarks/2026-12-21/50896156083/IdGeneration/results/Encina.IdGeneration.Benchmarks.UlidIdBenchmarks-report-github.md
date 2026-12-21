```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|----------:|--------:|------:|--------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 596.4 ns |  10.83 ns | 7.16 ns |  1.10 |    0.02 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 537.7 ns |   8.84 ns | 5.84 ns |  0.99 |    0.02 |      - |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 542.4 ns |  10.63 ns | 7.03 ns |  1.00 |    0.00 |      - |      40 B |        1.00 |
|                   |            |                |             |          |           |         |       |         |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 610.0 ns | 106.77 ns | 5.85 ns |  1.12 |    0.01 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 542.2 ns | 120.67 ns | 6.61 ns |  1.00 |    0.01 |      - |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 543.8 ns |  84.16 ns | 4.61 ns |  1.00 |    0.00 |      - |      40 B |        1.00 |
