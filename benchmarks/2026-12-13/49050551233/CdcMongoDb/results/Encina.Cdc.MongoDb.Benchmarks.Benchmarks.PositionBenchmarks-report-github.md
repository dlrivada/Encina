```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.44GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 110.418 ns | 1.8539 ns | 2.7175 ns | 15.10 |    0.83 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   7.331 ns | 0.2446 ns | 0.3661 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 508.142 ns | 5.5374 ns | 8.1167 ns | 69.48 |    3.58 | 0.0114 |    1024 B |       42.67 |
| ToBytes          | 475.113 ns | 5.6544 ns | 7.9267 ns | 64.97 |    3.36 | 0.0114 |    1008 B |       42.00 |
