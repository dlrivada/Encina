```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.74GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.402 ns | 0.0853 ns | 0.1276 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 47.050 ns | 0.7427 ns | 1.0652 ns |  6.36 |    0.18 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 40.329 ns | 0.2254 ns | 0.3374 ns |  5.45 |    0.10 | 0.0091 |     152 B |        6.33 |
