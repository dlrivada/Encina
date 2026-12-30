```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error      | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|-----------:|---------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    671.3 ns |   246.2 ns | 13.50 ns |  1.00 |    0.00 | 0.1726 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  4,486.6 ns | 1,288.6 ns | 70.63 ns |  6.68 |    0.15 | 0.4425 | 0.0076 | 0.0076 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 14,458.9 ns |   155.9 ns |  8.54 ns | 21.54 |    0.37 | 1.5717 | 0.0153 | 0.0153 |   9.86 KB |        7.65 |
| CircuitActivityScope      | 10,024.4 ns |   809.6 ns | 44.38 ns | 14.94 |    0.26 | 2.7771 |      - |      - |   7.31 KB |        5.67 |
