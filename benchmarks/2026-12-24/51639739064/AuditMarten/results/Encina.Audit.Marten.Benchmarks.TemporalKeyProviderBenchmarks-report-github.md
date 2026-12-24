```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.31GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.75 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   104.52 ns |  13.413 ns |  0.735 ns |  0.91 |    0.01 |    2 | 0.0037 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    81.82 ns |  10.452 ns |  0.573 ns |  0.71 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,099.52 ns |  41.010 ns |  2.248 ns | 18.23 |    0.07 |    3 | 0.0267 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,180.99 ns | 821.055 ns | 45.005 ns | 18.94 |    0.35 |    3 | 0.0076 | 0.0038 |     832 B |        2.48 |
| GetExistingKey         | 12          |   115.17 ns |   9.285 ns |  0.509 ns |  1.00 |    0.00 |    2 | 0.0039 |      - |     336 B |        1.00 |
