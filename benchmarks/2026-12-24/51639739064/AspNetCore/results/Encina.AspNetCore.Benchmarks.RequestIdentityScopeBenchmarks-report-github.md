```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------- |-----------:|----------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |   356.8 ns |  42.52 ns |  2.33 ns |  1.00 |    0.00 | 0.1736 | 0.0005 |   1.29 KB |        1.00 |
| AnonymousRequestScope     | 2,272.2 ns | 235.80 ns | 12.92 ns |  6.37 |    0.05 | 0.7286 | 0.0038 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 6,975.9 ns | 413.28 ns | 22.65 ns | 19.55 |    0.12 | 1.9760 | 0.0153 |   9.86 KB |        7.65 |
| CircuitActivityScope      | 5,109.4 ns | 551.96 ns | 30.26 ns | 14.32 |    0.11 | 1.4648 |      - |   7.31 KB |        5.67 |
