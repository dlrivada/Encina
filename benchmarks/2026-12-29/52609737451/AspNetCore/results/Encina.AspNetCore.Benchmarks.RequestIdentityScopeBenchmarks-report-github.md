```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error      | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|-----------:|---------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    797.3 ns |   826.5 ns | 45.30 ns |  1.00 |    0.00 | 0.1717 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  5,134.3 ns |   475.1 ns | 26.04 ns |  6.45 |    0.31 | 0.3738 | 0.0076 | 0.0076 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 16,937.5 ns |   258.2 ns | 14.15 ns | 21.29 |    1.02 | 1.0986 | 0.0305 | 0.0305 |   9.86 KB |        7.65 |
| CircuitActivityScope      | 10,475.7 ns | 1,500.9 ns | 82.27 ns | 13.17 |    0.64 | 0.8087 | 0.0305 | 0.0305 |   7.31 KB |        5.67 |
