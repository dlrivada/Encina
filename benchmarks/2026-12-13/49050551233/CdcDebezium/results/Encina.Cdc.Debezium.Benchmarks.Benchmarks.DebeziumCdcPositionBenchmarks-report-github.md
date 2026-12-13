```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.100 ns | 0.0318 ns | 0.0476 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 54.925 ns | 0.7095 ns | 1.0620 ns |  7.74 |    0.16 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 42.383 ns | 0.7451 ns | 1.0687 ns |  5.97 |    0.15 | 0.0018 |     152 B |        6.33 |
