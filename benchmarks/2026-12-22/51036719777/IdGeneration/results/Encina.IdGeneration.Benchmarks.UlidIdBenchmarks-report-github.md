```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 405.5 ns |  1.56 ns | 1.03 ns |  1.08 | 0.0014 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 372.5 ns |  1.22 ns | 0.73 ns |  0.99 | 0.0005 |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 374.9 ns |  0.95 ns | 0.56 ns |  1.00 | 0.0005 |      40 B |        1.00 |
|                   |            |                |             |          |          |         |       |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 407.0 ns | 18.52 ns | 1.02 ns |  1.06 | 0.0014 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 375.6 ns | 12.06 ns | 0.66 ns |  0.98 | 0.0005 |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 383.5 ns |  7.85 ns | 0.43 ns |  1.00 | 0.0005 |      40 B |        1.00 |
