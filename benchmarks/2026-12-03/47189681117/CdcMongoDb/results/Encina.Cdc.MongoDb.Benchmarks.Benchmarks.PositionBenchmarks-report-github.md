```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.74 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 102.263 ns |  16.909 ns |  0.9268 ns | 17.66 |    0.22 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   5.790 ns |   1.173 ns |  0.0643 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 459.158 ns |  69.971 ns |  3.8353 ns | 79.31 |    0.95 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 417.907 ns | 189.681 ns | 10.3970 ns | 72.18 |    1.70 | 0.0601 |    1008 B |       42.00 |
