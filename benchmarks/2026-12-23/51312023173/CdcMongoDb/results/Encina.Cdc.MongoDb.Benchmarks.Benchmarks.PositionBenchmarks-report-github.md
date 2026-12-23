```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 120.547 ns |  8.7144 ns | 0.4777 ns | 16.51 |    0.07 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.302 ns |  0.3392 ns | 0.0186 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 613.614 ns | 89.3430 ns | 4.8972 ns | 84.04 |    0.61 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 558.939 ns | 31.2785 ns | 1.7145 ns | 76.55 |    0.26 | 0.0601 |    1008 B |       42.00 |
