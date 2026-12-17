```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.94 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 451.6 ns |  1.88 ns | 1.24 ns |  1.09 | 0.0014 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 413.7 ns |  2.23 ns | 1.47 ns |  1.00 | 0.0005 |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 415.5 ns |  1.54 ns | 0.92 ns |  1.00 | 0.0005 |      40 B |        1.00 |
|                   |            |                |             |          |          |         |       |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 451.9 ns | 18.69 ns | 1.02 ns |  1.08 | 0.0014 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 414.6 ns |  5.15 ns | 0.28 ns |  0.99 | 0.0005 |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 420.3 ns |  1.24 ns | 0.07 ns |  1.00 | 0.0005 |      40 B |        1.00 |
