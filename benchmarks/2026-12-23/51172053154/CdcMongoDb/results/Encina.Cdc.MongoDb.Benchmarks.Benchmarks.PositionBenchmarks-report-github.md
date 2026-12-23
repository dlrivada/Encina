```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.7 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 104.572 ns |  5.3922 ns | 0.2956 ns | 14.55 |    0.05 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   7.188 ns |  0.3841 ns | 0.0211 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 469.335 ns | 16.0455 ns | 0.8795 ns | 65.29 |    0.20 | 0.0119 |    1024 B |       42.67 |
| ToBytes          | 443.119 ns | 25.3405 ns | 1.3890 ns | 61.64 |    0.23 | 0.0119 |    1008 B |       42.00 |
