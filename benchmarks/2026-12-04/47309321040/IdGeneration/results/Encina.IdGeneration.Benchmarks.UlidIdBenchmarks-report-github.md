```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.72 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 461.1 ns |  1.10 ns | 0.65 ns |  1.08 | 0.0014 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 421.0 ns |  1.35 ns | 0.89 ns |  0.98 | 0.0005 |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 428.7 ns |  0.98 ns | 0.58 ns |  1.00 | 0.0005 |      40 B |        1.00 |
|                   |            |                |             |          |          |         |       |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 465.3 ns | 30.26 ns | 1.66 ns |  1.09 | 0.0014 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 422.3 ns | 23.20 ns | 1.27 ns |  0.99 | 0.0005 |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 427.8 ns | 14.07 ns | 0.77 ns |  1.00 | 0.0005 |      40 B |        1.00 |
