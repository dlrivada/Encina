```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 453.1 ns |  2.18 ns | 1.44 ns |  1.07 | 0.0014 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 414.4 ns |  0.96 ns | 0.57 ns |  0.98 | 0.0005 |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 422.4 ns |  3.40 ns | 2.25 ns |  1.00 | 0.0005 |      40 B |        1.00 |
|                   |            |                |             |          |          |         |       |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 450.3 ns | 36.07 ns | 1.98 ns |  1.08 | 0.0014 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 416.0 ns | 36.80 ns | 2.02 ns |  1.00 | 0.0005 |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 417.3 ns | 49.18 ns | 2.70 ns |  1.00 | 0.0005 |      40 B |        1.00 |
