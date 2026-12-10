```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.58 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 652.5 ns |  3.46 ns | 2.06 ns |  1.08 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 590.1 ns |  3.63 ns | 2.40 ns |  0.98 |      - |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 605.0 ns | 10.45 ns | 6.91 ns |  1.00 |      - |      40 B |        1.00 |
|                   |            |                |             |          |          |         |       |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 649.2 ns | 28.62 ns | 1.57 ns |  1.07 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 591.2 ns | 13.34 ns | 0.73 ns |  0.98 |      - |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 604.5 ns | 23.84 ns | 1.31 ns |  1.00 |      - |      40 B |        1.00 |
