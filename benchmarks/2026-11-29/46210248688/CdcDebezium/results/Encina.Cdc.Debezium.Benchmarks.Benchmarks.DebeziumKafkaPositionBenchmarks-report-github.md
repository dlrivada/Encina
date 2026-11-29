```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.09GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean         | Error     | StdDev     | Gen0   | Allocated |
|----------------- |-------------:|----------:|-----------:|-------:|----------:|
| ComparePositions |     1.751 ns | 0.0244 ns |  0.0349 ns |      - |         - |
| FromBytes        | 1,250.332 ns | 9.0664 ns | 13.5701 ns | 0.0439 |     744 B |
| ToBytes          |   557.538 ns | 7.9064 ns | 11.5891 ns | 0.0153 |     264 B |
