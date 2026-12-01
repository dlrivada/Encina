```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.06 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 657.9 ns |  3.27 ns | 1.95 ns |  1.10 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 584.8 ns |  1.81 ns | 1.20 ns |  0.98 |      - |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 596.3 ns |  2.75 ns | 1.82 ns |  1.00 |      - |      40 B |        1.00 |
|                   |            |                |             |          |          |         |       |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 640.5 ns |  8.19 ns | 0.45 ns |  1.07 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 589.3 ns | 19.55 ns | 1.07 ns |  0.99 |      - |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 598.1 ns | 20.00 ns | 1.10 ns |  1.00 |      - |      40 B |        1.00 |
