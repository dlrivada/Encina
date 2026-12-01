```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.03 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 659.5 ns |  6.10 ns | 4.04 ns |  1.10 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 587.8 ns |  2.60 ns | 1.55 ns |  0.98 |      - |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 600.3 ns |  7.74 ns | 4.60 ns |  1.00 |      - |      40 B |        1.00 |
|                   |            |                |             |          |          |         |       |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 640.6 ns | 17.72 ns | 0.97 ns |  1.06 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 585.1 ns | 35.05 ns | 1.92 ns |  0.97 |      - |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 603.9 ns | 37.54 ns | 2.06 ns |  1.00 |      - |      40 B |        1.00 |
