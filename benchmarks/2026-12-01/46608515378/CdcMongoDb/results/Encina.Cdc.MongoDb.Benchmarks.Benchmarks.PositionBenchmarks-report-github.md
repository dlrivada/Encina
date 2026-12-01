```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.78 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 136.965 ns |  11.1555 ns | 0.6115 ns | 19.90 |    0.11 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.883 ns |   0.5225 ns | 0.0286 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 628.983 ns | 165.4175 ns | 9.0671 ns | 91.38 |    1.19 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 559.733 ns |  17.3728 ns | 0.9523 ns | 81.32 |    0.32 | 0.0601 |    1008 B |       42.00 |
