```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  8.685 ns |  0.6944 ns | 0.0381 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 49.306 ns |  3.7613 ns | 0.2062 ns |  5.68 |    0.03 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 41.177 ns | 52.1944 ns | 2.8610 ns |  4.74 |    0.29 | 0.0091 |     152 B |        6.33 |
