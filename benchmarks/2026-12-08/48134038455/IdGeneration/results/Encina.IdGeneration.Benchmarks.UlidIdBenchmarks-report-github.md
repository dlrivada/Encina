```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 12.38 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 459.0 ns |  1.21 ns | 0.80 ns |  1.08 | 0.0014 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 415.6 ns |  0.66 ns | 0.43 ns |  0.98 | 0.0005 |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 425.2 ns |  0.72 ns | 0.48 ns |  1.00 | 0.0005 |      40 B |        1.00 |
|                   |            |                |             |          |          |         |       |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 456.5 ns |  1.38 ns | 0.08 ns |  1.07 | 0.0014 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 416.5 ns |  7.85 ns | 0.43 ns |  0.98 | 0.0005 |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 425.9 ns | 11.25 ns | 0.62 ns |  1.00 | 0.0005 |      40 B |        1.00 |
