```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 102.161 ns | 0.6728 ns | 1.0071 ns | 16.97 |    0.37 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.023 ns | 0.0810 ns | 0.1188 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 446.809 ns | 4.3904 ns | 6.2966 ns | 74.22 |    1.78 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 401.969 ns | 2.9763 ns | 4.2685 ns | 66.77 |    1.48 | 0.0601 |    1008 B |       42.00 |
