```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.64 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.386 ns | 0.6064 ns | 0.0332 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 38.418 ns | 4.8281 ns | 0.2646 ns |  6.02 |    0.05 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 32.286 ns | 4.2590 ns | 0.2334 ns |  5.06 |    0.04 | 0.0091 |     152 B |        6.33 |
