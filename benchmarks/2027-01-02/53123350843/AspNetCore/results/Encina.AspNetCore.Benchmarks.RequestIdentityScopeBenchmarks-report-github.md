```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error      | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------- |------------:|-----------:|---------:|------:|--------:|-------:|----------:|------------:|
| RequestWithoutScope       |    513.5 ns |   151.3 ns |  8.29 ns |  1.00 |    0.00 | 0.1726 |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  3,369.1 ns |   308.7 ns | 16.92 ns |  6.56 |    0.10 | 0.7286 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 10,793.1 ns | 1,093.7 ns | 59.95 ns | 21.02 |    0.31 | 1.9684 |   9.86 KB |        7.65 |
| CircuitActivityScope      |  7,599.3 ns |   352.9 ns | 19.35 ns | 14.80 |    0.21 | 1.4648 |   7.31 KB |        5.67 |
