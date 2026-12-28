```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error    | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|---------:|---------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    513.4 ns | 123.1 ns |  6.75 ns |  1.00 |    0.00 | 0.1717 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  3,533.9 ns | 596.8 ns | 32.71 ns |  6.88 |    0.10 | 0.5836 | 0.0038 | 0.0038 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 10,990.6 ns | 300.2 ns | 16.46 ns | 21.41 |    0.25 | 1.3123 |      - |      - |   9.86 KB |        7.65 |
| CircuitActivityScope      |  7,614.2 ns | 510.5 ns | 27.98 ns | 14.83 |    0.18 | 1.4648 |      - |      - |   7.31 KB |        5.67 |
