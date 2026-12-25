```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean       | Error       | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------- |-----------:|------------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |   353.0 ns |    92.21 ns |  5.05 ns |  1.00 |    0.00 | 0.1736 | 0.0005 |   1.29 KB |        1.00 |
| AnonymousRequestScope     | 2,265.2 ns |   361.73 ns | 19.83 ns |  6.42 |    0.09 | 0.7286 | 0.0038 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 7,149.7 ns | 1,197.49 ns | 65.64 ns | 20.26 |    0.30 | 1.9760 | 0.0153 |   9.86 KB |        7.65 |
| CircuitActivityScope      | 5,122.7 ns |   720.27 ns | 39.48 ns | 14.51 |    0.20 | 1.4648 |      - |   7.31 KB |        5.67 |
