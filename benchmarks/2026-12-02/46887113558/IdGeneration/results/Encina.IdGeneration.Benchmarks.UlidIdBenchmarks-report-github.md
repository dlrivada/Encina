```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method            | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------ |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Generate_ToString | Job-YFEFPZ | 10             | Default     | 692.2 ns |   1.48 ns |  0.88 ns |  1.10 |    0.00 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | Job-YFEFPZ | 10             | Default     | 609.6 ns |   4.79 ns |  3.17 ns |  0.97 |    0.01 |      - |      40 B |        1.00 |
| Generate          | Job-YFEFPZ | 10             | Default     | 626.7 ns |   3.62 ns |  2.39 ns |  1.00 |    0.00 |      - |      40 B |        1.00 |
|                   |            |                |             |          |           |          |       |         |        |           |             |
| Generate_ToString | ShortRun   | 3              | 1           | 670.2 ns | 369.97 ns | 20.28 ns |  1.09 |    0.03 | 0.0010 |     120 B |        3.00 |
| NewUlid_Direct    | ShortRun   | 3              | 1           | 604.7 ns |  42.37 ns |  2.32 ns |  0.98 |    0.01 |      - |      40 B |        1.00 |
| Generate          | ShortRun   | 3              | 1           | 617.6 ns |  69.85 ns |  3.83 ns |  1.00 |    0.00 |      - |      40 B |        1.00 |
