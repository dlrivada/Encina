```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 122.727 ns | 32.0075 ns | 1.7544 ns | 15.74 |    0.20 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.795 ns |  0.6041 ns | 0.0331 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 649.795 ns | 82.4355 ns | 4.5186 ns | 83.36 |    0.59 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 590.764 ns | 19.8324 ns | 1.0871 ns | 75.79 |    0.30 | 0.0601 |    1008 B |       42.00 |
